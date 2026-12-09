using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence;

internal sealed class PlaylistRepository(
    PlaylistDbContext db, PlaylistStore playlistStore, GuildWriteTransaction transaction) : IPlaylistRepository, IGuildPlaylistTracks
{
    public Task<bool> DeleteAsync(PlaylistMutationTarget target, CancellationToken ct)
    {
        return transaction.RunAsync(target.GuildId, async _ =>
            await playlistStore.Target(target).ExecuteDeleteAsync(ct) == 1, ct);
    }

    public Task<bool> SetArtworkAsync(PlaylistMutationTarget target, string? uri, CancellationToken ct)
    {
        return transaction.RunAsync(target.GuildId, async _ =>
            await playlistStore.Target(target).ExecuteUpdateAsync(set => set.SetProperty(item => item.ArtworkUri, uri), ct) == 1, ct);
    }

    public Task<PlaylistMutationStatus> RenameAsync(PlaylistMutationTarget target, string name, CancellationToken ct)
    {
        return transaction.RunAsync(target.GuildId, async _ =>
        {
            if (await ExistsAsync(target.GuildId, name, ct))
            {
                return PlaylistMutationStatus.AlreadyExists;
            }

            var changed = await playlistStore.Target(target).ExecuteUpdateAsync(set => set.SetProperty(item => item.Name, name), ct);
            return changed == 1 ? PlaylistMutationStatus.Updated : PlaylistMutationStatus.TargetChanged;
        }, ct);
    }

    public Task<bool> ExistsAsync(ulong guildId, string name, CancellationToken ct)
    {
        return playlistStore.ExistsAsync(guildId, name, ct);
    }

    public Task<PlaylistCreationResult> CreateEmptyAsync(ulong guildId, string name, CancellationToken ct)
    {
        return transaction.RunAsync(guildId, async premium =>
        {
            if (await ExistsAsync(guildId, name, ct))
            {
                return new PlaylistCreationResult(PlaylistCreationStatus.AlreadyExists, name, null);
            }

            if (!premium && await playlistStore.IsFullAsync(guildId, ct))
            {
                return new PlaylistCreationResult(PlaylistCreationStatus.LimitReached, name, null);
            }

            var id = await playlistStore.InsertAsync(guildId, name, [], ct);
            return new PlaylistCreationResult(PlaylistCreationStatus.Created, name, id);
        }, ct);
    }

    public async Task<IReadOnlyList<PlaylistSummary>> GetByGuildAsync(ulong guildId, CancellationToken ct)
    {
        return await db.Set<PlaylistEntity>().Where(item => item.GuildId == guildId).OrderBy(item => item.Name)
            .Select(item => new PlaylistSummary(item.Id, item.GuildId, item.Name,
                db.Set<PlaylistTrackEntity>().Count(track => track.PlaylistId == item.Id), item.ArtworkUri))
            .ToListAsync(ct);
    }

    public Task<PlaylistMetadata?> GetByGuildAndNameAsync(ulong guildId, string name, CancellationToken ct)
    {
        return Metadata(db.Set<PlaylistEntity>().Where(item => item.GuildId == guildId && item.Name == name)).SingleOrDefaultAsync(ct);
    }

    public Task<PlaylistMetadata?> GetByIdAsync(long id, CancellationToken ct)
    {
        return Metadata(db.Set<PlaylistEntity>().Where(item => item.Id == id)).SingleOrDefaultAsync(ct);
    }

    public Task<IReadOnlyList<PlaylistTrack>> GetTracksAsync(long id, CancellationToken ct)
    {
        return GetTracksForPlaylistsAsync([id], ct);
    }

    public async Task<IReadOnlyList<PlaylistTrack>> GetTracksForPlaylistsAsync(IReadOnlyCollection<long> ids, CancellationToken ct)
    {
        return await Tracks(db.Set<PlaylistTrackEntity>().Where(item => ids.Contains(item.PlaylistId))).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PlaylistTrack>> ReadAsync(ulong guildId, IReadOnlyCollection<long> ids, CancellationToken ct)
    {
        var owned = db.Set<PlaylistEntity>().Where(item => item.GuildId == guildId && ids.Contains(item.Id)).Select(item => item.Id);
        return await Tracks(db.Set<PlaylistTrackEntity>().Where(item => owned.Contains(item.PlaylistId))).ToListAsync(ct);
    }

    private static IQueryable<PlaylistTrack> Tracks(IQueryable<PlaylistTrackEntity> tracks)
    {
        return tracks.OrderBy(item => item.PlaylistId).ThenBy(item => item.OrderNumber)
            .Select(item => new PlaylistTrack(item.Id, item.PlaylistId, item.OrderNumber, item.Source, item.TrackIdentifier, item.TrackUri));
    }

    private static IQueryable<PlaylistMetadata> Metadata(IQueryable<PlaylistEntity> playlists)
    {
        return playlists.Select(item => new PlaylistMetadata(item.Id, item.GuildId, item.Name, item.ArtworkUri));
    }
}
