using System.Text.Json;
using MelodiasMario.Playback.Core.BotCommands;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>Converts stored lifecycle JSON into a typed projection without exposing EF or outbox rows.</summary>
public sealed class PlaybackEventReader<TContext>(
    IDbContextFactory<TContext> factory
) : IPlaybackEventReader where TContext : DbContext
{
    /// <inheritdoc />
    public async Task<PlaybackEventBatch> ReadAsync(ulong guildId, long? after, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var page = await OutboxRepository.ReadAsync(db, guildId, after, cancellationToken);
        var events = page.Events.Select(MapEvent)
            .ToArray();

        return new PlaybackEventBatch(page.Head, events, page.PlaybackVersion, page.QueueVersion);
    }

    /// <summary>Rejects missing command state while retaining command-free business events.</summary>
    private static CommittedPlaybackEvent MapEvent(OutboxEntry entry)
    {
        BotControlCommandRecord? command = null;

        if (entry.CommandJson is not null)
        {
            command = JsonSerializer.Deserialize<BotControlCommandRecord>(entry.CommandJson)
                ?? throw new InvalidDataException("Missing command state.");
        }

        return new CommittedPlaybackEvent(
            entry.EventId,
            entry.Version,
            entry.Channel,
            entry.EventName,
            command,
            entry.PayloadJson,
            entry.StreamVersion,
            entry.OriginOperationId
        );
    }
}
