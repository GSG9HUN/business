using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Discovery.Persistence.Database;

namespace MelodiasMario.Discovery.Api;

internal static class DependencyInjection
{
    internal static void AddDiscoveryReadiness(this IServiceCollection services)
    {
        var checks = services.AddHealthChecks();
        services.AddSingleton<DiscoveryStoreStatus>();
        checks.AddCheck<DiscoveryReadiness>("discovery-store", tags: ["ready"], timeout: TimeSpan.FromSeconds(4));
    }

    /// <summary>Discovery accepts a dedicated REST origin and key only. Never inherit Playback's node settings.</summary>
    internal static void AddDiscoveryProvider(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSearchOptions(configuration);
        var origin = configuration["DiscoveryProvider:BaseAddress"];
        var password = configuration["DiscoveryProvider:Password"];
        var seconds = configuration.GetValue<int>("DiscoveryProvider:TimeoutSeconds");
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https")
            || address.UserInfo.Length != 0 || address.Query.Length != 0 || address.Fragment.Length != 0
            || address.AbsolutePath != "/" || string.IsNullOrWhiteSpace(password) || seconds is < 1 or > 10
            || !string.IsNullOrEmpty(configuration["LAVALINK_PASSWORD"])
            || !string.IsNullOrEmpty(configuration["LAVALINK_HOSTNAME"])
            || !string.IsNullOrEmpty(configuration["MusicSearch:Password"]))
        {
            throw new InvalidOperationException("Discovery requires isolated DiscoveryProvider REST settings and a 1-10 second timeout.");
        }

        services.PostConfigure<MusicSearchOptions>(options =>
        {
            options.BaseAddress = address.AbsoluteUri;
            options.Password = password;
            options.TimeoutSeconds = seconds;
        });
    }
}
