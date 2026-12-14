using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.Discovery;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Infrastructure.Clients;

public static class RemotePickerRegistration
{
    public static IServiceCollection AddRemotePicker(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = InternalClientSettings.Read(configuration, "playback", "discovery");
        services.AddHttpClient("discovery-picker", client => client.Timeout = TimeSpan.FromSeconds(3))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
            .RemoveAllLoggers();
        return services.AddSingleton<ISearchPickerClient>(provider =>
            new DiscoveryServiceClient(provider.GetRequiredService<IHttpClientFactory>(), settings));
    }
}
