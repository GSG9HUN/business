namespace API.Hosting.Configuration;

/// <summary>Maps required environment values to the existing authentication configuration keys.</summary>
internal static class ApiEnvironmentConfiguration
{
    /// <summary>Adds the required authentication environment values without changing their names.</summary>
    internal static void Configure(IConfigurationBuilder configuration)
    {
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [ApiStartupConstants.SigningKey] = GetRequiredEnvironmentVariable(ApiStartupConstants.AppAuthSigningKeyEnvironmentVariable),
            [ApiStartupConstants.Issuer] = GetRequiredEnvironmentVariable(ApiStartupConstants.AppAuthIssuerEnvironmentVariable),
            [ApiStartupConstants.Audience] = GetRequiredEnvironmentVariable(ApiStartupConstants.AppAuthAudienceEnvironmentVariable),
            [ApiStartupConstants.OAuthClientId] = GetRequiredEnvironmentVariable(ApiStartupConstants.DiscordOauthClientIdEnvironmentVariable),
            [ApiStartupConstants.OAuthClientSecret] = GetRequiredEnvironmentVariable(
                ApiStartupConstants.DiscordOauthClientSecretEnvironmentVariable
            ),
            [ApiStartupConstants.OAuthRedirectUri] = GetRequiredEnvironmentVariable(
                ApiStartupConstants.DiscordOauthRedirectUriEnvironmentVariable
            ),
            [ApiStartupConstants.OAuthAndroidRedirectUri] = GetRequiredEnvironmentVariable(
                ApiStartupConstants.DiscordOauthAndroidRedirectUriEnvironmentVariable
            )
        });
    }

    /// <summary>Reads a required environment value and preserves the existing missing-value error.</summary>
    internal static string GetRequiredEnvironmentVariable(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);

        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"Missing required environment variable: {name}.")
            : value;
    }
}
