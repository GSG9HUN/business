using MelodiasMario.Identity.Core.Language;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>Bootstraps guilds and bounds the premium rights observed by Playback.</summary>
public sealed class PlaybackGuildService(
    IGuildRepository guildRepository,
    IGuildLanguageRepository guildLanguageRepository,
    IPlaybackEntitlementReader playbackEntitlementReader
)
{
    private static readonly TimeSpan MaximumGrantLifetime = TimeSpan.FromMinutes(1);

    /// <summary>Creates a missing guild without premium rights before resolving its preferred language.</summary>
    public async Task<string> EnsureAvailableAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await guildRepository.EnsureGuildExistsAsync(guildId, cancellationToken);

        return await guildLanguageRepository.ReadAsync(guildId, cancellationToken) ?? LanguageCode.English;
    }

    /// <summary>Checks current entitlement for a delegated guild operation.</summary>
    public Task<bool> IsPremiumAsync(ulong guildId, CancellationToken cancellationToken)
    {
        return guildRepository.IsPremiumAsync(guildId, cancellationToken);
    }

    /// <summary>Limits each grant to the earlier of the stored expiration and one minute after database capture.</summary>
    public async Task<(DateTimeOffset Captured, IReadOnlyList<(ulong GuildId, DateTimeOffset Expires)> Grants)> GetGrantsAsync(
        CancellationToken cancellationToken
    )
    {
        var snapshot = await playbackEntitlementReader.ReadPremiumAsync(cancellationToken);
        var deadline = snapshot.Captured + MaximumGrantLifetime;
        var grants = snapshot.Grants.Select(grant => (
                grant.GuildId,
                grant.Until is { } until && until < deadline ? until : deadline
            ))
            .ToArray();

        return (snapshot.Captured, grants);
    }
}
