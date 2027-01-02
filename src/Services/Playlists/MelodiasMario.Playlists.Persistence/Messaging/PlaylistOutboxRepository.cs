using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence.Messaging;

/// <summary>Reads head and records in one statement, even when retention advances concurrently.</summary>
public sealed class PlaylistOutboxRepository(PlaylistDbContext db) : IPlaylistEventReader
{
    private const int PageSize = 64;

    /// <inheritdoc />
    async Task<(long Head, IReadOnlyList<PlaylistChange> Events)> IPlaylistEventReader.ReadAsync(
        ulong guildId,
        long? after,
        CancellationToken cancellationToken
    )
    {
        var page = await ReadAsync(guildId, after, cancellationToken);
        var changes = page.Events.Select(entry => new PlaylistChange(
            entry.Version,
            entry.PlaylistId,
            entry.EventName,
            entry.OriginOperationId
        ))
            .ToArray();

        return (page.Head, changes);
    }

    /// <summary>
    /// Reads the head version and a list of playlist outbox entries for a specific guild, optionally filtering by a version threshold.
    /// </summary>
    /// <param name="guildId">The ID of the guild.</param>
    /// <param name="after">The version threshold to filter events after.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A tuple containing the head version and a list of playlist outbox entries.</returns>
    public async Task<(long Head, List<PlaylistOutboxEntry> Events)> ReadAsync(ulong guildId, long? after, CancellationToken ct)
    {
        var cursor = after ?? long.MaxValue;
        var heads = db.Set<PlaylistEventHeadEntity>()
            .AsNoTracking()
            .Where(head => head.GuildId == guildId);
        var events = db.Set<PlaylistOutboxEntity>()
            .AsNoTracking()
            .Where(entry => entry.Version > cursor);

        var rows = await heads.LeftJoin(
            events,
            head => head.GuildId,
            entry => entry.GuildId,
            (head, entry) => new { Head = head.Version, Entry = entry }
        )
            .OrderBy(row => row.Entry!.Version)
            .Take(PageSize)
            .Select(row => new
            {
                row.Head,
                Event = row.Entry == null ? null : new PlaylistOutboxEntry(
                    row.Entry.Version,
                    row.Entry.PlaylistId,
                    row.Entry.EventName,
                    row.Entry.OriginOperationId
                )
            })
            .ToListAsync(ct);

        var entries = rows.Select(row => row.Event)
            .OfType<PlaylistOutboxEntry>()
            .ToList();

        return (rows.FirstOrDefault()?.Head ?? 0L, entries);
    }
}
