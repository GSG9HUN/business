using System.Collections.Immutable;
using System.Data;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence;

internal sealed class PlaylistSnapshotReader(PlaylistDbContext playlistDbContext) : IPlaylistSnapshotReader
{
    public async Task<StoredPlaylist?> ReadAsync(
        ulong guildId, long? playlistId, string? name, CancellationToken cancellationToken)
    {
        await using var transaction = await playlistDbContext.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead, cancellationToken);
        var playlists = playlistDbContext.Set<PlaylistEntity>().AsNoTracking().Where(item => item.GuildId == guildId);
        var playlist = playlistId is long id
            ? await playlists.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            : await playlists.SingleOrDefaultAsync(item => item.Name == name, cancellationToken);

        if (playlist is null)
        {
            return null;
        }

        var tracks = await playlistDbContext.Set<PlaylistTrackEntity>().AsNoTracking()
            .Where(item => item.PlaylistId == playlist.Id)
            .OrderBy(item => item.OrderNumber)
            .Select(item => new PlaylistTrack(item.Id, item.PlaylistId, item.OrderNumber,
                item.Source, item.TrackIdentifier, item.TrackUri))
            .ToListAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return new StoredPlaylist(guildId, playlist.Id, playlist.Name, tracks.ToImmutableArray());
    }
}
