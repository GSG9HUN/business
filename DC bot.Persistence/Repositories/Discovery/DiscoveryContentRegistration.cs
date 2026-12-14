using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Infrastructure.Tracks;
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

        return services.AddRemoteContent(configuration, mobileApi);
    }
}
