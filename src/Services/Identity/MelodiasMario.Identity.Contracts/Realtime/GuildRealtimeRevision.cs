namespace MelodiasMario.Identity.Contracts.Realtime;

/// <summary>
/// Represents a revision of the guild realtime state, including the version and active premium guilds.
/// </summary>
/// <param name="Version"></param>
/// <param name="ActivePremiumGuilds"></param>
/// <param name="MembershipVersion">Changes only when the set of guilds changes.</param>
public sealed record GuildRealtimeRevision(
    long Version,
    string ActivePremiumGuilds,
    long MembershipVersion
);
