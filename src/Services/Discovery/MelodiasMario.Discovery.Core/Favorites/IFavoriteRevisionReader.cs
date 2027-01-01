namespace MelodiasMario.Discovery.Core.Favorites;

/// <summary>Reads committed favorite revisions and operation origins for a batch of users.</summary>
public interface IFavoriteRevisionReader
{
    /// <summary>Includes users with no previous changes at revision zero.</summary>
    Task<Dictionary<ulong, (long Version, string?[] Origins)>> ReadAsync(ulong[] userIds, CancellationToken cancellationToken);
}
