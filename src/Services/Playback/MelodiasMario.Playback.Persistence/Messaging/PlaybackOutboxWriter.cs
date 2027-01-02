using System.Runtime.ExceptionServices;
using MelodiasMario.Playback.Persistence.BotCommands;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>Serializes appends per guild and maintains the event history inside the caller's transaction.</summary>
internal static class PlaybackOutboxWriter
{
    private const int HighPartShift = 32;
    private const int RetainedEvents = 1024;

    /// <summary>Uses the caller's transaction with a separate tracker to avoid saving unrelated pending changes.</summary>
    internal static async Task AppendAsync(DbContext db, PlaybackOutboxEntity entry, CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational())
        {
            return;
        }

        var transaction = db.Database.CurrentTransaction
            ?? throw new InvalidOperationException("A playback event must share the mutation transaction.");
        var stream = OutboxStreamResolver.Resolve(entry.Channel, entry.EventName);
        var options = new DbContextOptionsBuilder<PlaybackCommandDbContext>().UseNpgsql(db.Database.GetDbConnection())
            .Options;
        await using var writer = new PlaybackCommandDbContext(options);
        await writer.Database.UseTransactionAsync(transaction.GetDbTransaction(), cancellationToken);

        await LockGuildAsync(writer, (ulong)entry.GuildId, cancellationToken);
        await AssignVersionsAsync(writer, entry, stream, cancellationToken);
        await PruneHistoryAsync(writer, entry, cancellationToken);
        await SaveEventAsync(writer, entry, cancellationToken);
    }

    /// <summary>Acquires the existing two-part transaction lock before reading either version counter.</summary>
    private static Task LockGuildAsync(DbContext writer, ulong guildId, CancellationToken cancellationToken)
    {
        var high = unchecked((int)(guildId >> HighPartShift));
        var low = unchecked((int)guildId);
        return writer.CurrentRole().Select(role => Pg.PairLock(high, low) != null)
            .SingleAsync(cancellationToken);
    }

    /// <summary>Advances the guild head and, for state changes, the corresponding stream revision.</summary>
    private static async Task AssignVersionsAsync(
        DbContext writer,
        PlaybackOutboxEntity entry,
        string? stream,
        CancellationToken cancellationToken
    )
    {
        var revisions = writer.Set<PlaybackStreamVersionEntity>()
            .Where(revision => revision.Stream == stream);
        var current = await writer.Set<PlaybackStreamEntity>()
            .Where(head => head.GuildId == entry.GuildId)
            .LeftJoin(
                revisions,
                head => head.GuildId,
                revision => revision.GuildId,
                (head, revision) => new { Head = head, Revision = revision }
            )
            .SingleOrDefaultAsync(cancellationToken);

        var head = current?.Head;

        if (head is null)
        {
            head = new PlaybackStreamEntity { GuildId = entry.GuildId };
            writer.Add(head);
        }

        head.Version = checked(head.Version + 1);
        entry.Version = head.Version;

        if (stream is null)
        {
            return;
        }

        var revision = current?.Revision;

        if (revision is null)
        {
            revision = new PlaybackStreamVersionEntity { GuildId = entry.GuildId, Stream = stream };
            writer.Add(revision);
        }

        revision.Version = checked(revision.Version + 1);
        entry.StreamVersion = revision.Version;
    }

    /// <summary>Removes events outside the retention window, counting the event being appended.</summary>
    private static async Task PruneHistoryAsync(DbContext writer, PlaybackOutboxEntity entry, CancellationToken cancellationToken)
    {
        if (entry.Version <= RetainedEvents)
        {
            return;
        }

        var cutoff = entry.Version - RetainedEvents;
        await writer.Set<PlaybackOutboxEntity>()
            .Where(previous => previous.GuildId == entry.GuildId && previous.Version <= cutoff)
            .ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>Persists the counters and event together and exposes PostgreSQL errors to the caller's retry policy.</summary>
    private static async Task SaveEventAsync(DbContext writer, PlaybackOutboxEntity entry, CancellationToken cancellationToken)
    {
        writer.Add(entry);

        try
        {
            await writer.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException databaseError)
        {
            ExceptionDispatchInfo.Throw(databaseError);
        }
    }
}
