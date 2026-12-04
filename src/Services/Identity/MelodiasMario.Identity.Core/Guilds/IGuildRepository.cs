namespace MelodiasMario.Identity.Core.Guilds;

/// <summary>
/// Owns guild existence and premium entitlement. Voice preferences belong to Playback.
/// </summary>
public interface IGuildRepository
{
    Task EnsureGuildExistsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the stored premium flag and expiration at the time of the query.
    /// </summary>
    Task<bool> IsPremiumAsync(
        ulong guildId,
        CancellationToken cancellationToken = default);

    Task UpsertPremiumAsync(
        ulong guildId,
        bool isPremium,
        DateTimeOffset? premiumUntilUtc,
        CancellationToken cancellationToken = default);
}
