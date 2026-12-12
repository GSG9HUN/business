using DC_bot.Repositories.Discovery;
using DC_bot.Service.Music.Discovery;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.InternalHttp.Clients;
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

        var settings = InternalClientSettings.Read(configuration, "playback", "discovery");
        services.AddHttpClient("discovery-picker", client => client.Timeout = TimeSpan.FromSeconds(3))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
            .RemoveAllLoggers();
        return services.AddSingleton<ISearchPickerClient>(provider =>
            new DiscoveryServiceClient(provider.GetRequiredService<IHttpClientFactory>(), settings));
    }
}
