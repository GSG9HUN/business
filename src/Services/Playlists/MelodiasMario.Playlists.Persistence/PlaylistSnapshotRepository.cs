using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence;

/// <summary>Creates idempotent queue snapshots inside the guild write transaction.</summary>
internal sealed class PlaylistSnapshotRepository(
    PlaylistDbContext db, PlaylistStore playlistStore, PlaylistSnapshotReader playlistSnapshotReader,
    PlaylistTrackLimits limits, GuildWriteTransaction transaction) : IPlaylistSnapshotRepository
{
    public Task<StoredPlaylist?> ReadAsync(ulong guildId, long? playlistId, string? name, CancellationToken ct)
    {
        return playlistSnapshotReader.ReadAsync(guildId, playlistId, name, ct);
    }

    /// <inheritdoc />
    public Task<SnapshotResult> CreateAsync(PlaylistSnapshot snapshot, string fingerprint, CancellationToken ct)
    {
        return transaction.RunAsync(snapshot.GuildId, async premium =>
        {
            var receipt = await db.Set<SnapshotReceipt>()
                .AsNoTracking()
                .Where(item => item.GuildId == snapshot.GuildId
                    && item.UserId == snapshot.UserId
                    && item.RequestId == snapshot.RequestId)
                .Select(item => new { item.Fingerprint, item.PlaylistId })
                .SingleOrDefaultAsync(ct);

            if (receipt is not null)
            {
                return receipt.Fingerprint == fingerprint
                    ? new SnapshotResult(receipt.PlaylistId, null)
                    : new SnapshotResult(null, "IdempotencyConflict");
            }

            if (!premium && snapshot.Tracks.Length > Math.Max(1, limits.MaxTracks))
            {
                return new SnapshotResult(null, "TrackLimitExceeded");
            }

            if (!premium && await playlistStore.IsFullAsync(snapshot.GuildId, ct))
            {
                return new SnapshotResult(null, "PlaylistLimitReached");
            }

            if (await playlistStore.ExistsAsync(snapshot.GuildId, snapshot.Name, ct))
            {
                return new SnapshotResult(null, "PlaylistAlreadyExists");
            }

            var tracks = snapshot.Tracks.Select(item => new PlaylistTrackInput("Queue", item.Identifier, item.Url)).ToArray();
            var id = await playlistStore.InsertAsync(snapshot.GuildId, snapshot.Name, tracks, ct);
            db.Add(new SnapshotReceipt
            {
                GuildId = snapshot.GuildId,
                UserId = snapshot.UserId,
                RequestId = snapshot.RequestId,
                Fingerprint = fingerprint,
                PlaylistId = id
            });
            return new SnapshotResult(id, null);
        }, ct);
    }
}
