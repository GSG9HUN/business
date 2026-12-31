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
    private const int RetainedEvents = 1024;
    private const int PageSize = 128;
    private const string PlaybackChannel = "playback_state_updates";

    /// <summary>
    /// Appends an event within the caller's mutation transaction.
    /// </summary>
    internal static Task AppendInvalidationAsync(DbContext db, ulong guildId, string channel, string eventName, CancellationToken cancellationToken) =>
        InsertAsync(db, guildId, channel, eventName, null, null, cancellationToken);

    internal static Task AppendCommandAsync(DbContext db, BotControlCommandRecord command, CancellationToken ct)
    {
        var name = command.State switch
        {
            BotControlCommandState.Pending => BotControlEventNames.BotControlCommandCreated,
            BotControlCommandState.Started => BotControlEventNames.BotControlCommandStarted,
            BotControlCommandState.Done => BotControlEventNames.BotControlCommandSucceeded,
            BotControlCommandState.Failed => BotControlEventNames.BotControlCommandFailed,
            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };
        return InsertAsync(db, command.GuildId, "bot_control_command_updates", name, command with
        {
            PayloadJson = null
        }, null, ct);
    }

    internal static Task AppendVolumeAsync(DbContext db, ulong guildId, VolumeChangedPayload volume, CancellationToken ct) =>
        InsertAsync(db, guildId, PlaybackChannel, PlaybackEventNames.VolumeChanged, null, JsonSerializer.Serialize(volume, JsonSerializerOptions.Web), ct);

    internal static Task AppendRepeatAsync(DbContext db, ulong guildId, RepeatModeChangedPayload repeat, CancellationToken ct) =>
        InsertAsync(db, guildId, PlaybackChannel, PlaybackEventNames.RepeatModeChanged, null, JsonSerializer.Serialize(repeat, JsonSerializerOptions.Web), ct);

    internal static Task AppendRestartAsync(DbContext db, ulong guildId, PlaybackStateChangedPayload state, CancellationToken ct) =>
        InsertAsync(db, guildId, PlaybackChannel, PlaybackEventNames.PlaybackRestarted, null, JsonSerializer.Serialize(state, JsonSerializerOptions.Web), ct);

    internal static Task AppendPositionAsync(DbContext db, ulong guildId, PlaybackStateChangedPayload state, bool seek, CancellationToken ct)
    {
        var name = seek ? PlaybackEventNames.PlaybackPositionChanged : state.IsPaused
                ? PlaybackEventNames.PlaybackPaused
                : PlaybackEventNames.PlaybackResumed;

        return InsertAsync(db, guildId, PlaybackChannel, name, null,
            JsonSerializer.Serialize(state, JsonSerializerOptions.Web), ct);
    }

    /// <summary>Stores the origin in the same transaction as its change. Lifecycle records keep their own command payload.</summary>
    private static async Task InsertAsync(
        DbContext db,
        ulong guildId,
        string channel,
        string eventName,
        BotControlCommandRecord? command,
        string? payloadJson,
        CancellationToken cancellationToken
    )
    {
        if (!db.Database.IsRelational())
        {
            return;
        }

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("A playback event must share the mutation transaction.");
        }

        var guild = (decimal)guildId;

        var originOperationId = command is null ? CommandEventScope.OriginFor(guildId) : null;
        var stream = OutboxStreamResolver.Resolve(channel, eventName);

        var commandJson = command is null
            ? null
            : JsonSerializer.Serialize(command);

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            WITH head AS (
                INSERT INTO public.playback_streams (
                    guild_id,
                    version
                )
                VALUES ({guild}, 1)
                ON CONFLICT (guild_id)
                DO UPDATE SET
                    version = playback_streams.version + 1
                RETURNING guild_id, version
            ),
            stream_head AS (
                INSERT INTO public.playback_stream_versions (
                    guild_id,
                    stream,
                    version
                )
                SELECT
                    h.guild_id,
                    CAST({stream} AS text),
                    1
                FROM head h
                WHERE CAST({stream} AS text) IS NOT NULL
                ON CONFLICT (guild_id, stream)
                DO UPDATE SET
                    version = playback_stream_versions.version + 1
                RETURNING version
            ),
            prune AS (
                DELETE FROM public.playback_outbox o
                USING head h
                WHERE o.guild_id = h.guild_id
                    AND o.version <= h.version - {RetainedEvents}
            )
            INSERT INTO public.playback_outbox (
                guild_id,
                version,
                event_id,
                channel,
                event_name,
                command_json,
                payload_json,
                stream_version,
                origin_operation_id
            )
            SELECT
                h.guild_id,
                h.version,
                {Guid.NewGuid()},
                {channel},
                {eventName},
                CAST({commandJson} AS text),
                CAST({payloadJson} AS jsonb),
                s.version,
                CAST({originOperationId} AS text)
            FROM head h
            LEFT JOIN stream_head s ON TRUE;
            """,
            cancellationToken
        );
    }

    /// <summary>
    /// Reads a consistent outbox page and its current stream revisions.
    /// </summary>
    public static async Task<(long Head, IReadOnlyList<OutboxEntry> Events, long PlaybackVersion, long QueueVersion)> ReadAsync(DbContext db, ulong guildId, long? after, CancellationToken cancellationToken)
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

    private static Task<OutboxHead> ReadHeadAsync(DbContext db, decimal guildId, CancellationToken cancellationToken)
    {
        return db.Database.SqlQuery<OutboxHead>(
            $"""
            SELECT
                COALESCE((
                    SELECT version
                    FROM public.playback_streams
                    WHERE guild_id = {guildId}
                ), 0) AS "Version",

                COALESCE((
                    SELECT version
                    FROM public.playback_stream_versions
                    WHERE guild_id = {guildId}
                        AND stream = {PlaybackRealtimeStreams.Playback}
                ), 0) AS "PlaybackVersion",

                COALESCE((
                    SELECT version
                    FROM public.playback_stream_versions
                    WHERE guild_id = {guildId}
                        AND stream = {PlaybackRealtimeStreams.Queue}
                ), 0) AS "QueueVersion"
            """
        ).SingleAsync(cancellationToken);
    }

    /// <summary>Reads committed events with their original operation IDs in guild order.</summary>
    private static async Task<IReadOnlyList<OutboxEntry>> ReadEventsAsync(
        DbContext db,
        decimal guildId,
        long cursor,
        CancellationToken cancellationToken
    )
    {
        return await db.Database.SqlQuery<OutboxEntry>(
            $"""
            SELECT
                version AS "Version",
                event_id AS "EventId",
                channel AS "Channel",
                event_name AS "EventName",
                command_json AS "CommandJson",
                payload_json::text AS "PayloadJson",
                stream_version AS "StreamVersion",
                origin_operation_id AS "OriginOperationId"
            FROM public.playback_outbox
            WHERE guild_id = {guildId}
                AND version > {cursor}
            ORDER BY version
            LIMIT {PageSize}
            """
        ).ToListAsync(cancellationToken);
    }
}
