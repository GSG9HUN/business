namespace MelodiasMario.Application.Guilds.Authorization;

/// <summary>Describes the persisted membership and premium access decision.</summary>
public enum GuildAccessResult
{
    /// <summary>The user is a member and the guild has active premium.</summary>
    Allowed,

    /// <summary>The user has no persisted guild membership.</summary>
    Forbidden,

    /// <summary>The guild has no active premium entitlement.</summary>
    PremiumRequired
}
