using DC_bot.Db;
using DC_bot.Entities.Playlists;
using DC_bot.Interface.Service.Persistence.Exceptions;
using DC_bot.Interface.Service.Persistence.Models.Playlists;
using DC_bot.Interface.Service.Persistence.Playlists;
using DC_bot.Repositories.Guilds;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Playlists;

/// <summary>
/// Reads and mutates playlist state using short-lived contexts from the injected EF factory.
/// </summary>
/// <param name = "dbContextFactory">The injected factory used to create a fresh context for each operation or transaction attempt.</param>
public class PlaylistRepository(IDbContextFactory<BotDbContext> dbContextFactory) : IPlaylistRepository
{

    /// <inheritdoc />
    public async Task<long?> CreateSnapshotAsync(
        ulong guildId,
        string playlistName,
        IReadOnlyList<PlaylistTrackCreateRecord> tracks,
        int maxPlaylists,
        int maxTracks,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var snapshot = tracks.ToArray();

        try
        {
            return await PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync<BotDbContext, long?>(
                dbContextFactory,
                async (dbContext, ct) =>
                {
                    await GuildDataBootstrapper.EnsureExistsAsync(dbContext, guildId, ct);
                    var isPremium = await GuildPremiumQuery.IsActiveAsync(dbContext, guildId, ct);

                    if (!isPremium && snapshot.Length > Math.Max(1, maxTracks))
                    {
                        throw new ArgumentException("The playlist track limit was exceeded.", nameof(tracks));
                    }

                    var count = await dbContext.Playlists.CountAsync(item => item.GuildId == guildId, ct);

                    if (!isPremium && count >= Math.Max(1, maxPlaylists))
                    {
                        return null;
                    }

                    return await InsertSnapshotAsync(dbContext, guildId, playlistName, snapshot, ct);
                },
                cancellationToken);
        }
        catch (Exception exception) when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            throw new UniqueConstraintConflictException("The playlist name is already in use.", exception);
        }
    }

    internal static async Task<long> InsertSnapshotAsync(
        BotDbContext dbContext, ulong guildId, string playlistName,
        IReadOnlyList<PlaylistTrackCreateRecord> tracks, CancellationToken ct)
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
    public async Task<PlaylistRecord?> GetByGuildAndNameAsync(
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
    public async Task<PlaylistRecord?> GetByIdAsync(long playlistId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.Playlists.AsNoTracking()
            .FirstOrDefaultAsync(playlist => playlist.Id == playlistId, cancellationToken);
        return entity is null ? null : MapToRecord(entity);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PlaylistSummaryRecord>> GetByGuildAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Playlists.AsNoTracking()
            .Where(playlist => playlist.GuildId == guildId)
            .OrderBy(playlist => playlist.Name)
            .Select(playlist => new PlaylistSummaryRecord(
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
        ulong guildId,
        long playlistId,
        string? expectedName,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var affectedRows = await MatchTarget(dbContext, guildId, playlistId, expectedName)
            .ExecuteDeleteAsync(cancellationToken);

        return affectedRows > 0;
    }

    /// <inheritdoc/>
    public async Task<bool> RenameAsync(
        ulong guildId,
        long playlistId,
        string? expectedName,
        string newName,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int affectedRows;

        try
        {
            affectedRows = await MatchTarget(dbContext, guildId, playlistId, expectedName)
                .ExecuteUpdateAsync(setters => setters.SetProperty(playlist => playlist.Name, newName), cancellationToken);
        }
        catch (Exception exception) when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            throw new UniqueConstraintConflictException($"Playlist '{newName}' already exists for guild '{guildId}'.", exception);
        }

        return affectedRows > 0;
    }

    /// <inheritdoc/>
    public async Task<long> CreatePlaylistAsync(ulong guildId, string playlistName, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await GuildDataBootstrapper.EnsureExistsAsync(dbContext, guildId, cancellationToken);
        var playlist = new PlaylistEntity
        {
            GuildId = guildId,
            Name = playlistName
        };
        dbContext.Playlists.Add(playlist);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception)when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            throw new UniqueConstraintConflictException($"Playlist '{playlistName}' already exists for guild '{guildId}'.", exception);
        }

        return playlist.Id;
    }

    /// <inheritdoc />
    public async Task<bool> SetArtworkAsync(
        ulong guildId,
        long playlistId,
        string? expectedName,
        string? artworkUri,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var affectedRows = await MatchTarget(dbContext, guildId, playlistId, expectedName)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(playlist => playlist.ArtworkUri, artworkUri),
                cancellationToken);
        return affectedRows > 0;
    }

    private static IQueryable<PlaylistEntity> MatchTarget(
        BotDbContext dbContext,
        ulong guildId,
        long playlistId,
        string? expectedName)
    {
        return dbContext.Playlists.Where(playlist => playlist.GuildId == guildId
            && playlist.Id == playlistId
            && (expectedName == null || playlist.Name == expectedName));
    }

    /// <summary>
    /// Copies persisted entity values into an immutable storage contract without exposing EF tracking.
    /// </summary>
    /// <param name = "entity">The entity value used by this storage contract.</param>
    /// <returns>The mapped, normalized, or configured value described above.</returns>
    private static PlaylistRecord MapToRecord(PlaylistEntity entity)
    {
        return new PlaylistRecord(
            entity.Id,
            entity.GuildId,
            entity.Name,
            entity.ArtworkUri);
    }
}
