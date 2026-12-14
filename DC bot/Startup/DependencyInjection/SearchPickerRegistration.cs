using DC_bot.Repositories.Discovery;
using DC_bot.Service.Music.Discovery;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot.Startup.DependencyInjection;

public static class SearchPickerRegistration
{
    public static IServiceCollection AddSearchPicker(this IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("DiscoveryOwner:RemoteEnabled") && !configuration.GetValue<bool>("DiscoveryPicker:RemoteEnabled"))
        {
            services.AddSingleton<ISearchSettingsRepository, LegacySearchSettingsRepository>();
            services.AddSingleton<ConfigureSearchPickerUseCase>();
            return services.AddSingleton<ISearchPickerClient, LocalSearchPickerClient>();
        }

        return services.AddRemotePicker(configuration);
    }
}
