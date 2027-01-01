namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Distinguishes a missing guild or stale observation from an authorization denial.</summary>
public enum PlaylistAccessFailure
{
    /// <summary>Identity did not find the guild.</summary>
    GuildNotFound,

    /// <summary>The grant expired before it could be used.</summary>
    Expired,

    /// <summary>The actor is not a guild member.</summary>
    MembershipRequired,

    /// <summary>The operation requires a premium guild.</summary>
    PremiumRequired
}
