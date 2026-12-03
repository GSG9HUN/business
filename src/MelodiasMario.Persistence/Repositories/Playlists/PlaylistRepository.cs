using MelodiasMario.Db;
using MelodiasMario.Entities.Playlists;
using MelodiasMario.Interface.Service.Persistence.Exceptions;
using MelodiasMario.Interface.Service.Persistence.Models.Playlists;
using MelodiasMario.Interface.Service.Persistence.Playlists;
using MelodiasMario.Repositories.Guilds;
using MelodiasMario.Repositories.Shared;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Repositories.Playlists;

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
            return await PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync<long?>(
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

                    var playlist = new PlaylistEntity { GuildId = guildId, Name = playlistName };
                    dbContext.Playlists.Add(playlist);
                    await dbContext.SaveChangesAsync(ct);
                    var entities = snapshot.Select((track, index) => new PlaylistTrackEntity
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
                },
                cancellationToken);
        }
        catch (Exception exception) when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            throw new UniqueConstraintConflictException("The playlist name is already in use.", exception);
        }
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
    public async Task<bool> DeleteByGuildAndNameAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var affectedRows = await dbContext.Playlists.Where(playlist => playlist.GuildId == guildId && playlist.Name == playlistName)
            .ExecuteDeleteAsync(cancellationToken);
        return affectedRows > 0;
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteByIdAsync(long playlistId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var affectedRows = await dbContext.Playlists.Where(playlist => playlist.Id == playlistId)
            .ExecuteDeleteAsync(cancellationToken);
        return affectedRows > 0;
    }

    /// <inheritdoc/>
    public async Task<bool> RenameAsync(
        ulong guildId,
        string currentName,
        string newName,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int affectedRows;
        try
        {
            affectedRows = await dbContext.Playlists.Where(playlist => playlist.GuildId == guildId && playlist.Name == currentName)
                .ExecuteUpdateAsync(setters => setters.SetProperty(playlist => playlist.Name, newName), cancellationToken);
        }
        catch (Exception exception)when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            throw new UniqueConstraintConflictException($"Playlist '{newName}' already exists for guild '{guildId}'.", exception);
        }

        return affectedRows > 0;
    }

    /// <inheritdoc/>
    public async Task<bool> RenameByIdAsync(long playlistId, string newName, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int affectedRows;
        try
        {
            affectedRows = await dbContext.Playlists.Where(playlist => playlist.Id == playlistId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(playlist => playlist.Name, newName), cancellationToken);
        }
        catch (Exception exception)when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            throw new UniqueConstraintConflictException($"Playlist id '{playlistId}' could not be renamed to '{newName}' because the name already exists for the guild.", exception);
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
    public async Task<bool> SetArtworkAsync(long playlistId, string? artworkUri, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var affectedRows = await dbContext.Playlists.Where(playlist => playlist.Id == playlistId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(playlist => playlist.ArtworkUri, artworkUri),
                cancellationToken);
        return affectedRows > 0;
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
