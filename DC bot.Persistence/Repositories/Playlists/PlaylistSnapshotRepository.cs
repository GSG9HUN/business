using System.Collections.Immutable;
using System.Data;
using DC_bot.Db;
using DC_bot.Entities.Playlists;
using DC_bot.Repositories.Guilds;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Playlists;

/// <summary>Owns snapshot storage only. Queue capture and network calls complete outside these transactions.</summary>
public sealed class PlaylistSnapshotRepository(
    IDbContextFactory<BotDbContext> dbContextFactory,
    PlaylistTrackLimits limits) : IPlaylistSnapshotRepository
{
    public Task<SnapshotResult> CreateAsync(PlaylistSnapshot snapshot, string fingerprint, CancellationToken cancellationToken)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(
            dbContextFactory, async (db, ct) =>
            {
                var receipts = db.Set<PlaylistSnapshotReceipt>();
                var receipt = await receipts.SingleOrDefaultAsync(item => item.GuildId == snapshot.GuildId
                    && item.UserId == snapshot.UserId && item.RequestId == snapshot.RequestId, ct);

                if (receipt is not null)
                {
                    return receipt.Fingerprint == fingerprint
                        ? new SnapshotResult(receipt.PlaylistId, null)
                        : new SnapshotResult(null, "IdempotencyConflict");
                }

                await GuildDataBootstrapper.EnsureExistsAsync(db, snapshot.GuildId, ct);
                var playlists = db.Playlists.Where(item => item.GuildId == snapshot.GuildId);

                if (!await GuildPremiumQuery.IsActiveAsync(db, snapshot.GuildId, ct))
                {
                    if (snapshot.Tracks.Length > Math.Max(1, limits.MaxTracks))
                    {
                        return new SnapshotResult(null, "TrackLimitExceeded");
                    }

                    if (await playlists.CountAsync(ct) >= Math.Max(1, limits.MaxPlaylists))
                    {
                        return new SnapshotResult(null, "PlaylistLimitReached");
                    }
                }

                if (await playlists.AnyAsync(item => item.Name == snapshot.Name, ct))
                {
                    return new SnapshotResult(null, "PlaylistAlreadyExists");
                }

                var tracks = snapshot.Tracks.Select(item => new PlaylistTrackInput(
                    "Queue", item.Identifier, item.Url)).ToArray();
                var id = await PlaylistRepository.InsertSnapshotAsync(db, snapshot.GuildId, snapshot.Name, tracks, ct);
                receipts.Add(new PlaylistSnapshotReceipt
                {
                    GuildId = snapshot.GuildId,
                    UserId = snapshot.UserId,
                    RequestId = snapshot.RequestId,
                    Fingerprint = fingerprint,
                    PlaylistId = id
                });
                await db.SaveChangesAsync(ct);

                return new SnapshotResult(id, null);
            }, cancellationToken);
    }

    public async Task<StoredPlaylist?> ReadAsync(
        ulong guildId, long? playlistId, string? name, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var playlists = db.Playlists.AsNoTracking().Where(item => item.GuildId == guildId);
        var playlist = playlistId is long id
            ? await playlists.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            : await playlists.SingleOrDefaultAsync(item => item.Name == name, cancellationToken);

        if (playlist is null)
        {
            return null;
        }

        var tracks = await db.PlaylistTracks.AsNoTracking().Where(item => item.PlaylistId == playlist.Id)
            .OrderBy(item => item.OrderNumber)
            .Select(item => new PlaylistTrack(item.Id, item.PlaylistId, item.OrderNumber,
                item.Source, item.TrackIdentifier, item.TrackUri))
            .ToListAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return new StoredPlaylist(guildId, playlist.Id, playlist.Name, tracks.ToImmutableArray());
    }
}
