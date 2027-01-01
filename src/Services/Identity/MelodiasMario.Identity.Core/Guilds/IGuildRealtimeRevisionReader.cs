namespace MelodiasMario.Identity.Core.Guilds;

/// <summary>Reads membership and premium revisions in a single database snapshot.</summary>
public interface IGuildRealtimeRevisionReader
{
    /// <summary>Includes users without persisted revisions with their initial revision values.</summary>
    Task<Dictionary<ulong, (long Version, string PremiumGuilds, long MembershipVersion)>> ReadAsync(
        ulong[] userIds,
        CancellationToken cancellationToken
    );
}
