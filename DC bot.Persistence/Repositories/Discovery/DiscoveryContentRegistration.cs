using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Infrastructure.Tracks;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot.Repositories.Discovery;

/// <summary>Choose one favorite writer for the entire process at startup.</summary>
public static class DiscoveryContentRegistration
{
    public static IServiceCollection AddDiscoveryContent(this IServiceCollection services, IConfiguration configuration, bool mobileApi)
    {
        if (!configuration.GetValue<bool>("DiscoveryOwner:RemoteEnabled") && !configuration.GetValue<bool>("DiscoveryContent:RemoteEnabled"))
        {
            services.AddSingleton<IFavoriteRepository, FavoriteRepository>();
            services.AddFavoriteOperations().AddTrackProviders();
            return services.AddSingleton<IDiscoveryClient, LocalDiscoveryClient>();
        }

        var settings = InternalClientSettings.Read(configuration, mobileApi ? "mobile-gateway" : "playback", "discovery");
        services.AddHttpClient("discovery-content", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(32);
            client.MaxResponseContentBufferSize = 8 * 1024 * 1024;
        }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
            .RemoveAllLoggers();
        return services.AddSingleton<IDiscoveryClient>(provider =>
            new TrackDiscoveryClient(provider.GetRequiredService<IHttpClientFactory>(), settings));
    }
}
