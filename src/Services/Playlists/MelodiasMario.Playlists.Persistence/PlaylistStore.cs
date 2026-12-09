using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence;

internal sealed class PlaylistStore(PlaylistDbContext db, PlaylistTrackLimits limits)
{
    internal IQueryable<PlaylistEntity> Target(PlaylistMutationTarget target)
    {
        return db.Set<PlaylistEntity>().Where(item => item.GuildId == target.GuildId && item.Id == target.PlaylistId
            && (target.ExpectedName == null || item.Name == target.ExpectedName));
    }

    internal async Task<bool> IsFullAsync(ulong guildId, CancellationToken ct)
    {
        return await db.Set<PlaylistEntity>().CountAsync(item => item.GuildId == guildId, ct) >= Math.Max(1, limits.MaxPlaylists);
    }

    internal Task<bool> ExistsAsync(ulong guildId, string name, CancellationToken ct)
    {
        return db.Set<PlaylistEntity>().AnyAsync(item => item.GuildId == guildId && item.Name == name, ct);
    }

    internal async Task<long> InsertAsync(ulong guildId, string name, IReadOnlyList<PlaylistTrackInput> tracks, CancellationToken ct)
    {
        var playlist = new PlaylistEntity { GuildId = guildId, Name = name };
        db.Add(playlist);
        await db.SaveChangesAsync(ct);

        for (var index = 0; index < tracks.Count; index++)
        {
            AddTrack(playlist.Id, index + 1, tracks[index]);
        }

        return playlist.Id;
    }

    internal void AddTrack(long playlistId, int position, PlaylistTrackInput track)
    {
        db.Add(new PlaylistTrackEntity
        {
            PlaylistId = playlistId,
            OrderNumber = position,
            Source = track.Source,
            TrackIdentifier = track.TrackIdentifier,
            TrackUri = track.TrackUri
        });
    }
}
