using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Favorites.Models;
using MelodiasMario.Discovery.Persistence.Database;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Discovery.Persistence.Favorites;

/// <summary>Scopes each favorite operation to its owner and preserves the realtime trigger's operation ID.</summary>
public sealed class FavoriteRepository(
    IDbContextFactory<DiscoveryDbContext> contextFactory,
    Func<string?>? currentOperation = null
) : IFavoriteRepository
{
    private const string OwnerTrackKey = "favorite_track_user_id_track_key_key";
    private const int PageSize = 10;
    private const int FirstPage = 1;

    /// <inheritdoc />
    public async Task<int> CountAsync(ulong userId, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await OwnedTracks(db, userId).CountAsync(cancellationToken);
    }

    /// <summary>Returns the original metadata even when another writer inserts the same key concurrently.</summary>
    public async Task<FavoriteTrackRecord> AddAsync(
        ulong userId,
        string trackKey,
        string trackIdentifier,
        string title,
        string author,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SetOriginAsync(currentOperation?.Invoke() ?? string.Empty, cancellationToken);

        var track = new FavoriteTrackEntity
        {
            UserId = userId,
            TrackKey = trackKey,
            TrackIdentifier = trackIdentifier,
            Title = title,
            Author = author
        };

        var inserted = await db.TryInsertAsync(track, OwnerTrackKey, cancellationToken);

        while (!inserted)
        {
            var matches = OwnedTracks(db, userId).Where(row => row.TrackKey == trackKey);
            var original = await Project(matches).SingleOrDefaultAsync(cancellationToken);

            if (original is not null)
            {
                await transaction.CommitAsync(cancellationToken);
                return original;
            }

            // A concurrent delete removed the conflicting row before this transaction could read it.
            inserted = await db.TryInsertAsync(track, OwnerTrackKey, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new FavoriteTrackRecord(track.Id, track.TrackIdentifier, track.Title, track.Author);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FavoriteTrackRecord>> ListAsync(ulong userId, int page, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(page);
        var offset = checked((page - FirstPage) * PageSize);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var tracks = OwnedTracks(db, userId).OrderBy(track => track.Id)
            .Skip(offset)
            .Take(PageSize);

        return await Project(tracks).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FavoriteTrackRecord?> GetAsync(ulong userId, long id, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var tracks = OwnedTracks(db, userId).Where(track => track.Id == id);
        return await Project(tracks).SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FavoriteTrackRecord?> FindByTrackKeyAsync(ulong userId, string trackKey, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var tracks = OwnedTracks(db, userId).Where(track => track.TrackKey == trackKey);
        return await Project(tracks).SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>Keeps the transaction-local origin and the trigger-producing delete in the same transaction.</summary>
    public async Task<bool> RemoveAsync(ulong userId, long id, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SetOriginAsync(currentOperation?.Invoke() ?? string.Empty, cancellationToken);
        var deleted = await OwnedTracks(db, userId).Where(track => track.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return deleted == 1;
    }

    /// <summary>Restricts reads to a single owner before applying pagination or a lookup.</summary>
    private static IQueryable<FavoriteTrackEntity> OwnedTracks(DiscoveryDbContext db, ulong userId)
    {
        return db.FavoriteTracks.AsNoTracking()
            .Where(track => track.UserId == (decimal)userId);
    }

    /// <summary>Fetches only the columns exposed by the favorites contract.</summary>
    private static IQueryable<FavoriteTrackRecord> Project(IQueryable<FavoriteTrackEntity> tracks)
    {
        return tracks.Select(track => new FavoriteTrackRecord(track.Id, track.TrackIdentifier, track.Title, track.Author));
    }
}
