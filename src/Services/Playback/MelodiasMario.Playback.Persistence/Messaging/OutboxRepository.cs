using System.Data;
using System.Text.Json;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Realtime;
using MelodiasMario.Playback.Core.Realtime.Payloads;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>
/// Stores committed playback changes and their independent stream revisions.
/// </summary>
public static class OutboxRepository
{
    private const int PageSize = 128;

    /// <summary>Records a state change that clients must reload from the owning service.</summary>
    internal static Task AppendInvalidationAsync(
        DbContext db,
        ulong guildId,
        string channel,
        string eventName,
        CancellationToken cancellationToken
    )
    {
        var entry = CreateStateEvent(guildId, channel, eventName);
        return PlaybackOutboxWriter.AppendAsync(db, entry, cancellationToken);
    }

    /// <summary>Records the command lifecycle without exposing the original request payload.</summary>
    internal static Task AppendCommandAsync(DbContext db, BotControlCommandRecord command, CancellationToken ct)
    {
        var eventName = command.State switch
        {
            BotControlCommandState.Pending => BotControlEventNames.BotControlCommandCreated,
            BotControlCommandState.Started => BotControlEventNames.BotControlCommandStarted,
            BotControlCommandState.Done => BotControlEventNames.BotControlCommandSucceeded,
            BotControlCommandState.Failed => BotControlEventNames.BotControlCommandFailed,
            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };

        var entry = new PlaybackOutboxEntity
        {
            GuildId = command.GuildId,
            EventId = Guid.NewGuid(),
            Channel = OutboxStreamResolver.CommandChannel,
            EventName = eventName,
            CommandJson = JsonSerializer.Serialize(command with { PayloadJson = null })
        };

        return PlaybackOutboxWriter.AppendAsync(db, entry, ct);
    }

    /// <summary>Publishes the confirmed volume on its independent stream.</summary>
    internal static Task AppendVolumeAsync(DbContext db, ulong guildId, VolumeChangedPayload volume, CancellationToken ct)
    {
        return AppendPlaybackAsync(db, guildId, PlaybackEventNames.VolumeChanged, volume, ct);
    }

    /// <summary>Publishes the confirmed repeat mode.</summary>
    internal static Task AppendRepeatAsync(DbContext db, ulong guildId, RepeatModeChangedPayload repeat, CancellationToken ct)
    {
        return AppendPlaybackAsync(db, guildId, PlaybackEventNames.RepeatModeChanged, repeat, ct);
    }

    /// <summary>Publishes the playback state after restarting the track.</summary>
    internal static Task AppendRestartAsync(DbContext db, ulong guildId, PlaybackStateChangedPayload state, CancellationToken ct)
    {
        return AppendPlaybackAsync(db, guildId, PlaybackEventNames.PlaybackRestarted, state, ct);
    }

    /// <summary>Distinguishes seeking from pausing or resuming at the reported position.</summary>
    internal static Task AppendPositionAsync(
        DbContext db,
        ulong guildId,
        PlaybackStateChangedPayload state,
        bool seek,
        CancellationToken ct
    )
    {
        var eventName = (seek, state.IsPaused) switch
        {
            (true, _) => PlaybackEventNames.PlaybackPositionChanged,
            (false, true) => PlaybackEventNames.PlaybackPaused,
            (false, false) => PlaybackEventNames.PlaybackResumed
        };

        return AppendPlaybackAsync(db, guildId, eventName, state, ct);
    }

    /// <summary>Serializes typed state payloads with the web contract shared by realtime clients.</summary>
    private static Task AppendPlaybackAsync<TPayload>(
        DbContext db,
        ulong guildId,
        string eventName,
        TPayload payload,
        CancellationToken ct
    )
    {
        var entry = CreateStateEvent(guildId, OutboxStreamResolver.PlaybackChannel, eventName);
        entry.PayloadJson = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web);
        return PlaybackOutboxWriter.AppendAsync(db, entry, ct);
    }

    /// <summary>Correlates state changes with the originating operation for the same guild.</summary>
    private static PlaybackOutboxEntity CreateStateEvent(ulong guildId, string channel, string eventName)
    {
        return new PlaybackOutboxEntity
        {
            GuildId = guildId,
            EventId = Guid.NewGuid(),
            Channel = channel,
            EventName = eventName,
            OriginOperationId = CommandEventScope.OriginFor(guildId)
        };
    }

    /// <summary>
    /// Reads a consistent outbox page and its current stream revisions.
    /// </summary>
    public static async Task<(long Head, IReadOnlyList<OutboxEntry> Events, long PlaybackVersion, long QueueVersion)> ReadAsync(
        DbContext db,
        ulong guildId,
        long? after,
        CancellationToken cancellationToken
    )
    {
        var guild = (decimal)guildId;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);

        var head = await ReadHeadAsync(db, guild, cancellationToken);

        IReadOnlyList<OutboxEntry> events = [];

        if (after is { } cursor && cursor < head.Version)
        {
            events = await ReadEventsAsync(db, guild, cursor, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return (head.Version, events, head.PlaybackVersion, head.QueueVersion);
    }

    /// <summary>Reads both stream revisions even when no guild head has been written yet.</summary>
    private static Task<OutboxHead> ReadHeadAsync(DbContext db, decimal guildId, CancellationToken cancellationToken)
    {
        var revisions = db.Set<PlaybackStreamVersionEntity>()
            .AsNoTracking()
            .Where(revision => revision.GuildId == guildId);

        return db.Set<PlaybackStreamEntity>()
            .AsNoTracking()
            .Where(head => head.GuildId == guildId)
            .Select(head => (long?)head.Version)
            .DefaultIfEmpty()
            .Select(head => new OutboxHead(
                head ?? 0L,
                revisions.Where(revision => revision.Stream == PlaybackRealtimeStreams.Playback)
                    .Select(revision => revision.Version)
                    .FirstOrDefault(),
                revisions.Where(revision => revision.Stream == PlaybackRealtimeStreams.Queue)
                    .Select(revision => revision.Version)
                    .FirstOrDefault()
            ))
            .SingleAsync(cancellationToken);
    }

    /// <summary>Reads committed events with their original operation IDs in guild order.</summary>
    private static async Task<IReadOnlyList<OutboxEntry>> ReadEventsAsync(
        DbContext db,
        decimal guildId,
        long cursor,
        CancellationToken cancellationToken
    )
    {
        return await db.Set<PlaybackOutboxEntity>()
            .AsNoTracking()
            .Where(entry => entry.GuildId == guildId && entry.Version > cursor)
            .OrderBy(entry => entry.Version)
            .Take(PageSize)
            .Select(entry => new OutboxEntry(
                entry.Version,
                entry.EventId,
                entry.Channel,
                entry.EventName,
                entry.CommandJson,
                entry.PayloadJson,
                entry.StreamVersion,
                entry.OriginOperationId
            ))
            .ToListAsync(cancellationToken);
    }
}
