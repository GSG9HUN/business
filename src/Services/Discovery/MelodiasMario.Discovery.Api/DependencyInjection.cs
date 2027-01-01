using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.InternalHttp.Constants;

namespace MelodiasMario.Discovery.Api;

/// <summary>Configures Discovery storage probes and its dedicated provider connection.</summary>
internal static class DependencyInjection
{
    private const int MinimumProviderTimeoutSeconds = 1;
    private const int MaximumProviderTimeoutSeconds = 10;
    private const string ReadinessCheck = "discovery-store";
    private const string BaseAddressKey = "DiscoveryProvider:BaseAddress";
    private const string PasswordKey = "DiscoveryProvider:Password";
    private const string TimeoutKey = "DiscoveryProvider:TimeoutSeconds";
    private const string LavalinkPasswordKey = "LAVALINK_PASSWORD";
    private const string LavalinkHostKey = "LAVALINK_HOSTNAME";
    private const string MusicSearchPasswordKey = "MusicSearch:Password";
    private static readonly TimeSpan ReadinessTimeout = TimeSpan.FromSeconds(4);

    internal static void AddDiscoveryReadiness(this IServiceCollection services)
    {
        var checks = services.AddHealthChecks();
        checks.AddCheck<DiscoveryReadiness>(ReadinessCheck, tags: [InternalHttpDefaults.ReadinessTag], timeout: ReadinessTimeout);
    }

    /// <summary>Discovery accepts a dedicated REST origin and key only. Never inherit Playback's node settings.</summary>
    internal static void AddDiscoveryProvider(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSearchOptions(configuration);
        var origin = configuration[BaseAddressKey];
        var password = configuration[PasswordKey];
        var seconds = configuration.GetValue<int>(TimeoutKey);
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var address)
            || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps)
            || address.UserInfo.Length != 0 || address.Query.Length != 0 || address.Fragment.Length != 0
            || address.AbsolutePath != "/" || string.IsNullOrWhiteSpace(password)
            || seconds is < MinimumProviderTimeoutSeconds or > MaximumProviderTimeoutSeconds
            || !string.IsNullOrEmpty(configuration[LavalinkPasswordKey])
            || !string.IsNullOrEmpty(configuration[LavalinkHostKey])
            || !string.IsNullOrEmpty(configuration[MusicSearchPasswordKey]))
        {
            throw new InvalidOperationException(
                $"Discovery requires isolated DiscoveryProvider REST settings and a {MinimumProviderTimeoutSeconds}-{MaximumProviderTimeoutSeconds} second timeout."
            );
        }

        services.PostConfigure<MusicSearchOptions>(options =>
        {
            options.BaseAddress = address.AbsoluteUri;
            options.Password = password;
            options.TimeoutSeconds = seconds;
        });
    }
}
