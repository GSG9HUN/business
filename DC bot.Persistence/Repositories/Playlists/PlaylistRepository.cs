using DC_bot.Db;
using DC_bot.Entities.Playlists;
using DC_bot.Repositories.Guilds;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Playlists;

/// <summary>Implements the Playlists catalog against the baseline database until the old stack is retired.</summary>
public sealed class PlaylistRepository(
    IDbContextFactory<BotDbContext> dbContextFactory,
    PlaylistTrackLimits limits) : IPlaylistRepository
{
    public Task<PlaylistCreationResult> CreateEmptyAsync(ulong guildId, string playlistName, CancellationToken cancellationToken) =>
        CreateSnapshotAsync(guildId, playlistName, [], cancellationToken);

    internal async Task<PlaylistCreationResult> CreateSnapshotAsync(
        ulong guildId, string playlistName, IReadOnlyList<PlaylistTrackInput> tracks, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var snapshot = tracks.ToArray();

        try
        {
            return await PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(
                dbContextFactory,
                async (dbContext, ct) =>
                {
                    await GuildDataBootstrapper.EnsureExistsAsync(dbContext, guildId, ct);
                    if (!await GuildPremiumQuery.IsActiveAsync(dbContext, guildId, ct))
                    {
                        if (snapshot.Length > Math.Max(1, limits.MaxTracks))
                        {
                            throw new ArgumentException("The playlist track limit was exceeded.", nameof(tracks));
                        }

                        var count = await dbContext.Playlists.CountAsync(item => item.GuildId == guildId, ct);
                        if (count >= Math.Max(1, limits.MaxPlaylists))
                        {
                            return new PlaylistCreationResult(PlaylistCreationStatus.LimitReached, playlistName, null);
                        }
                    }

                    var id = await InsertSnapshotAsync(dbContext, guildId, playlistName, snapshot, ct);
                    return new PlaylistCreationResult(PlaylistCreationStatus.Created, playlistName, id);
                },
                cancellationToken);
        }
        catch (Exception exception) when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            return new PlaylistCreationResult(PlaylistCreationStatus.AlreadyExists, playlistName, null);
        }
    }

    internal static async Task<long> InsertSnapshotAsync(
        BotDbContext dbContext, ulong guildId, string playlistName,
        IReadOnlyList<PlaylistTrackInput> tracks, CancellationToken ct)
    {
        var playlist = new PlaylistEntity { GuildId = guildId, Name = playlistName };
        dbContext.Playlists.Add(playlist);
        await dbContext.SaveChangesAsync(ct);
        var entities = tracks.Select((track, index) => new PlaylistTrackEntity
        {
            PlaylistId = playlist.Id,
            OrderNumber = index + 1,
            Source = track.Source,
            TrackIdentifier = track.TrackIdentifier,
            TrackUri = track.TrackUri
        });
        dbContext.PlaylistTracks.AddRange(entities);
        await dbContext.SaveChangesAsync(ct);
        return playlist.Id;
    }

    /// <inheritdoc/>
    public async Task<PlaylistMetadata?> GetByGuildAndNameAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.Playlists.AsNoTracking()
            .FirstOrDefaultAsync(playlist => playlist.GuildId == guildId && playlist.Name == playlistName, cancellationToken);
        return entity is null ? null : MapToRecord(entity);
    }

    /// <inheritdoc/>
    public async Task<PlaylistMetadata?> GetByIdAsync(long playlistId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.Playlists.AsNoTracking()
            .FirstOrDefaultAsync(playlist => playlist.Id == playlistId, cancellationToken);
        return entity is null ? null : MapToRecord(entity);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PlaylistSummary>> GetByGuildAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Playlists.AsNoTracking()
            .Where(playlist => playlist.GuildId == guildId)
            .OrderBy(playlist => playlist.Name)
            .Select(playlist => new PlaylistSummary(
                playlist.Id,
                playlist.GuildId,
                playlist.Name,
                playlist.Tracks.Count,
                playlist.ArtworkUri))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsAsync(ulong guildId, string playlistName, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Playlists.AsNoTracking()
            .AnyAsync(playlist => playlist.GuildId == guildId && playlist.Name == playlistName, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteAsync(
        PlaylistMutationTarget target,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var affectedRows = await MatchTarget(dbContext, target)
            .ExecuteDeleteAsync(cancellationToken);

        return affectedRows > 0;
    }

    /// <inheritdoc/>
    public async Task<PlaylistMutationStatus> RenameAsync(
        PlaylistMutationTarget target, string newName, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        try
        {
            var affectedRows = await MatchTarget(dbContext, target)
                .ExecuteUpdateAsync(setters => setters.SetProperty(playlist => playlist.Name, newName), cancellationToken);
            return affectedRows > 0 ? PlaylistMutationStatus.Updated : PlaylistMutationStatus.TargetChanged;
        }
        catch (Exception exception) when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            return PlaylistMutationStatus.AlreadyExists;
        }
    }

    public async Task<bool> SetArtworkAsync(
        PlaylistMutationTarget target,
        string? artworkUri,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var affectedRows = await MatchTarget(dbContext, target)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(playlist => playlist.ArtworkUri, artworkUri),
                cancellationToken);
        return affectedRows > 0;
    }

    private static IQueryable<PlaylistEntity> MatchTarget(BotDbContext dbContext, PlaylistMutationTarget target)
    {
        return dbContext.Playlists.Where(playlist => playlist.GuildId == target.GuildId
            && playlist.Id == target.PlaylistId
            && (target.ExpectedName == null || playlist.Name == target.ExpectedName));
    }

    private static PlaylistMetadata MapToRecord(PlaylistEntity entity)
    {
        return new PlaylistMetadata(
            entity.Id,
            entity.GuildId,
            entity.Name,
            entity.ArtworkUri);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PlaylistTrack>> GetTracksAsync(
        long playlistId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await dbContext.PlaylistTracks.AsNoTracking()
            .Where(track => track.PlaylistId == playlistId)
            .OrderBy(track => track.OrderNumber)
            .ToListAsync(cancellationToken);
        return entities.Select(MapToRecord)
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PlaylistTrack>> GetTracksForPlaylistsAsync(
        IReadOnlyCollection<long> playlistIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(playlistIds);

        if (playlistIds.Count == 0)
        {
            return [];
        }

        var distinctPlaylistIds = playlistIds.Distinct()
            .ToList();
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await dbContext.PlaylistTracks.AsNoTracking()
            .Where(track => distinctPlaylistIds.Contains(track.PlaylistId))
            .OrderBy(track => track.PlaylistId)
            .ThenBy(track => track.OrderNumber)
            .ToListAsync(cancellationToken);
        return entities.Select(MapToRecord)
            .ToList();
    }

    /// <summary>
    /// Copies persisted entity values into an immutable storage contract without exposing EF tracking.
    /// </summary>
    /// <param name = "entity">The entity value used by this storage contract.</param>
    /// <returns>The mapped, normalized, or configured value described above.</returns>
    private static PlaylistTrack MapToRecord(PlaylistTrackEntity entity)
    {
        return new PlaylistTrack(entity.Id, entity.PlaylistId, entity.OrderNumber, entity.Source, entity.TrackIdentifier, entity.TrackUri);
    }
}
