namespace API.Hosting.Configuration;

/// <summary>Defines existing configuration keys and route values used during API composition.</summary>
internal static class ApiStartupConstants
{
    /// <summary>Identifies the existing AppAuthSection startup value.</summary>
    internal const string AppAuthSection = "AppAuth";

    /// <summary>Identifies the existing DiscordOAuthSection startup value.</summary>
    internal const string DiscordOAuthSection = "DiscordOAuth";

    /// <summary>Identifies the existing SigningKey startup value.</summary>
    internal const string SigningKey = "AppAuth:SigningKey";

    /// <summary>Identifies the existing Issuer startup value.</summary>
    internal const string Issuer = "AppAuth:Issuer";

    /// <summary>Identifies the existing Audience startup value.</summary>
    internal const string Audience = "AppAuth:Audience";

    /// <summary>Identifies the existing OAuthClientId startup value.</summary>
    internal const string OAuthClientId = "DiscordOAuth:ClientId";

    /// <summary>Identifies the existing OAuthClientSecret startup value.</summary>
    internal const string OAuthClientSecret = "DiscordOAuth:ClientSecret";

    /// <summary>Identifies the existing OAuthRedirectUri startup value.</summary>
    internal const string OAuthRedirectUri = "DiscordOAuth:RedirectUri";

    /// <summary>Identifies the existing OAuthAndroidRedirectUri startup value.</summary>
    internal const string OAuthAndroidRedirectUri = "DiscordOAuth:AndroidRedirectUri";

    /// <summary>Identifies the existing MobileUpdatesHubPath startup value.</summary>
    internal const string MobileUpdatesHubPath = "/hubs/mobile";

    /// <summary>Identifies the existing ApiPrefix startup value.</summary>
    internal const string ApiPrefix = "/api";

    /// <summary>Identifies the existing AppAuthSigningKeyEnvironmentVariable startup value.</summary>
    internal const string AppAuthSigningKeyEnvironmentVariable = "APP_AUTH_SIGNING_KEY";

    /// <summary>Identifies the existing AppAuthIssuerEnvironmentVariable startup value.</summary>
    internal const string AppAuthIssuerEnvironmentVariable = "APP_AUTH_ISSUER";

    /// <summary>Identifies the existing AppAuthAudienceEnvironmentVariable startup value.</summary>
    internal const string AppAuthAudienceEnvironmentVariable = "APP_AUTH_AUDIENCE";

    /// <summary>Identifies the existing DiscordOauthClientIdEnvironmentVariable startup value.</summary>
    internal const string DiscordOauthClientIdEnvironmentVariable = "DISCORD_OAUTH_CLIENT_ID";

    /// <summary>Identifies the existing DiscordOauthClientSecretEnvironmentVariable startup value.</summary>
    internal const string DiscordOauthClientSecretEnvironmentVariable = "DISCORD_OAUTH_CLIENT_SECRET";

    /// <summary>Identifies the existing DiscordOauthRedirectUriEnvironmentVariable startup value.</summary>
    internal const string DiscordOauthRedirectUriEnvironmentVariable = "DISCORD_OAUTH_REDIRECT_URI";

    /// <summary>Identifies the existing DiscordOauthAndroidRedirectUriEnvironmentVariable startup value.</summary>
    internal const string DiscordOauthAndroidRedirectUriEnvironmentVariable = "DISCORD_OAUTH_ANDROID_REDIRECT_URI";

    /// <summary>Identifies the existing PostgresHostEnvironmentVariable startup value.</summary>
    internal const string PostgresHostEnvironmentVariable = "POSTGRES_HOST";

    /// <summary>Identifies the existing PostgresPortEnvironmentVariable startup value.</summary>
    internal const string PostgresPortEnvironmentVariable = "POSTGRES_PORT";

    /// <summary>Identifies the existing PostgresDbEnvironmentVariable startup value.</summary>
    internal const string PostgresDbEnvironmentVariable = "POSTGRES_DB";

    /// <summary>Identifies the existing PostgresUserEnvironmentVariable startup value.</summary>
    internal const string PostgresUserEnvironmentVariable = "POSTGRES_USER";

    /// <summary>Identifies the existing PostgresPasswordEnvironmentVariable startup value.</summary>
    internal const string PostgresPasswordEnvironmentVariable = "POSTGRES_PASSWORD";

    /// <summary>Names the existing SignalR query parameter.</summary>
    internal const string AccessTokenQueryParameter = "access_token";

    /// <summary>Names the dotenv file searched during startup.</summary>
    internal const string DotEnvFileName = ".env";

    /// <summary>Retains the existing JWT lifetime validation clock tolerance in seconds.</summary>
    internal const int JwtClockSkewSeconds = 30;
}
