using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Discovery.Persistence.Favorites;

/// <summary>Reads the requested users' bounded revision histories in a single query.</summary>
public sealed class FavoriteRevisionReader(IDbContextFactory<DiscoveryDbContext> contextFactory) : IFavoriteRevisionReader
{
    /// <summary>Supplies an empty baseline for users without a stored revision.</summary>
    public async Task<Dictionary<ulong, (long Version, string?[] Origins)>> ReadAsync(
        ulong[] userIds,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var requested = userIds.Select(userId => (decimal)userId)
            .ToArray();
        var revisions = await db.FavoriteRevisions.AsNoTracking()
            .Where(revision => requested.Contains(revision.UserId))
            .Select(revision => new { revision.UserId, revision.Version, revision.Origins })
            .ToDictionaryAsync(revision => (ulong)revision.UserId, revision => (revision.Version, revision.Origins), cancellationToken);

        foreach (var userId in userIds)
        {
            revisions.TryAdd(userId, (default, []));
        }

        return revisions;
    }
}
