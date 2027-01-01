namespace MelodiasMario.Identity.Contracts.Constants;

/// <summary>Defines the Identity HTTP routes used by the mobile gateway.</summary>
public static class IdentityRoutes
{
    /// <summary>Base route for Identity requests.</summary>
    public const string Root = "/internal/v1/identity";

    /// <summary>Resolves requester names.</summary>
    public const string RequesterNames = "/requester-names";

    /// <summary>Starts authentication.</summary>
    public const string Start = "/auth/start";

    /// <summary>Completes the OAuth callback.</summary>
    public const string Callback = "/auth/callback";

    /// <summary>Exchanges a login ticket.</summary>
    public const string Exchange = "/auth/exchange";

    /// <summary>Refreshes the session.</summary>
    public const string Refresh = "/auth/refresh";

    /// <summary>Ends a session.</summary>
    public const string Logout = "/auth/logout";

    /// <summary>Reads the signed-in user.</summary>
    public const string CurrentUser = "/me";

    /// <summary>Reads the user profile.</summary>
    public const string Profile = "/profile";

    /// <summary>Updates user settings.</summary>
    public const string Settings = "/settings";

    /// <summary>Lists guild memberships.</summary>
    public const string Guilds = "/guilds";

    /// <summary>Reads a guild membership.</summary>
    public const string GuildDetail = "/guilds/detail";

    /// <summary>Checks guild access.</summary>
    public const string GuildAccess = "/guilds/access";

    /// <summary>Reads guild revisions.</summary>
    public const string GuildRevisions = "/realtime/guilds";
}
