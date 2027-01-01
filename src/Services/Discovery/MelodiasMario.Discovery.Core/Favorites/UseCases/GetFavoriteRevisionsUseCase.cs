namespace MelodiasMario.Discovery.Core.Favorites.UseCases;

/// <summary>Bounds the realtime polling request before deduplicating the requested users.</summary>
public sealed class GetFavoriteRevisionsUseCase(IFavoriteRevisionReader favoriteRevisionReader)
{
    private const int MaximumBatchSize = 250;

    /// <summary>Returns null for an invalid batch without issuing a database query.</summary>
    public async Task<Dictionary<ulong, (long Version, string?[] Origins)>?> ExecuteAsync(
        ulong[] userIds,
        CancellationToken cancellationToken
    )
    {
        if (userIds.Length is 0 or > MaximumBatchSize || userIds.Contains(0UL))
        {
            return null;
        }

        var distinctUsers = userIds.Distinct()
            .ToArray();
        return await favoriteRevisionReader.ReadAsync(distinctUsers, cancellationToken);
    }
}
