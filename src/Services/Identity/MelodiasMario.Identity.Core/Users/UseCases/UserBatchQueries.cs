using MelodiasMario.Identity.Core.Constants;
using MelodiasMario.Identity.Core.Guilds;

namespace MelodiasMario.Identity.Core.Users.UseCases;

/// <summary>Bounds gateway lookups before deduplicating the requested Discord identifiers.</summary>
public sealed class UserBatchQueries(
    IRequesterNameReader requesterNameReader,
    IGuildRealtimeRevisionReader guildRealtimeRevisionReader
)
{
    private const int MaximumRealtimeBatchSize = 250;

    /// <summary>Returns no result for a malformed or oversized requester batch.</summary>
    public async Task<IReadOnlyDictionary<ulong, string>?> GetNamesAsync(ulong[] userIds, CancellationToken cancellationToken)
    {
        var distinctIds = DistinctValidIds(userIds, IRequesterNameReader.BatchSize);

        return distinctIds is null ? null : await requesterNameReader.GetNamesAsync(distinctIds, cancellationToken);
    }

    /// <summary>Returns no result for a malformed or oversized revision batch.</summary>
    public async Task<IReadOnlyDictionary<ulong, (long Version, string PremiumGuilds, long MembershipVersion)>?> GetRevisionsAsync(
        ulong[] userIds,
        CancellationToken cancellationToken
    )
    {
        var distinctIds = DistinctValidIds(userIds, MaximumRealtimeBatchSize);

        return distinctIds is null ? null : await guildRealtimeRevisionReader.ReadAsync(distinctIds, cancellationToken);
    }

    /// <summary>Validates the original count so repeated identifiers cannot bypass batch limits.</summary>
    private static ulong[]? DistinctValidIds(ulong[]? userIds, int maximumCount)
    {
        if (userIds is not { Length: > 0 } || userIds.Length > maximumCount || userIds.Contains(AppConstants.InvalidId))
        {
            return null;
        }

        return userIds.Distinct()
            .ToArray();
    }
}
