namespace MelodiasMario.Identity.Core.Guilds;

/// <summary>Reads active premium guilds and their database observation time in one statement.</summary>
public interface IPlaybackEntitlementReader
{
    /// <summary>Includes the capture time even when no premium guilds are active.</summary>
    Task<(DateTimeOffset Captured, IReadOnlyList<(ulong GuildId, DateTimeOffset? Until)> Grants)> ReadPremiumAsync(
        CancellationToken cancellationToken
    );
}
