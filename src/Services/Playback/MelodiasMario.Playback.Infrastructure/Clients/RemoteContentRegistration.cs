using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Infrastructure.Clients;

public static class RemoteContentRegistration
{
    public static IServiceCollection AddRemoteContent(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = InternalClientSettings.Read(configuration, "playback", "discovery");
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
