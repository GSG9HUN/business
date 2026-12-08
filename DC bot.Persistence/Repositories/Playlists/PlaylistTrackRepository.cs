using DC_bot.Db;
using DC_bot.Entities.Playlists;
using DC_bot.Interface.Service.Persistence.Models.Playlists;
using DC_bot.Interface.Service.Persistence.Playlists;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Playlists;

/// <summary>
/// Reads playlist track state using short-lived contexts from the injected EF factory.
/// </summary>
/// <param name = "dbContextFactory">The injected factory used to create a fresh context for each operation or transaction attempt.</param>
public class PlaylistTrackRepository(IDbContextFactory<BotDbContext> dbContextFactory) : IPlaylistTrackRepository
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<PlaylistTrackRecord>> GetByPlaylistIdOrderedAsync(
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
    public async Task<IReadOnlyList<PlaylistTrackRecord>> GetByPlaylistIdsOrderedAsync(
        IReadOnlyCollection<long> playlistIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(playlistIds);

        if (playlistIds.Count == 0)
        {
            return[];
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
    private static PlaylistTrackRecord MapToRecord(PlaylistTrackEntity entity)
    {
        return new PlaylistTrackRecord(entity.Id, entity.PlaylistId, entity.OrderNumber, entity.Source, entity.TrackIdentifier, entity.TrackUri);
    }
}
