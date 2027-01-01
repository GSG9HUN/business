namespace MelodiasMario.InternalHttp.Constants;

/// <summary>Defines the HTTP conventions used by internal clients and endpoints.</summary>
public static class InternalHttpDefaults
{
    /// <summary>Prevents caching of private responses.</summary>
    public const string NoStore = "no-store";

    /// <summary>Checks availability for traffic.</summary>
    public const string ReadinessPath = "/health/ready";

    /// <summary>Checks process liveness.</summary>
    public const string LivenessPath = "/health/live";

    /// <summary>Selects checks required to serve traffic.</summary>
    public const string ReadinessTag = "ready";

    /// <summary>Prefixes the configured credentials for each authorized caller.</summary>
    public const string CallerKeyPrefix = "InternalAuth:Callers:";

    /// <summary>Names the guild identifier bound by internal routes.</summary>
    public const string GuildRouteKey = "guildId";
}
