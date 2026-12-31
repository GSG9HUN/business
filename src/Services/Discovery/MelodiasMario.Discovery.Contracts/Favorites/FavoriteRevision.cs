namespace MelodiasMario.Discovery.Contracts.Favorites;

/// <summary>One user's favorite history for the gateway's polling interval.</summary>
/// <param name="Version">Current monotonic revision.</param>
/// <param name="Origins">Most recent operation IDs first. Null entries represent independent changes.</param>
public sealed record FavoriteRevision(long Version, string?[] Origins);
