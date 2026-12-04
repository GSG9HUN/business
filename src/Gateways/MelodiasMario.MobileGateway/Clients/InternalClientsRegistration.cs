using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

internal static class InternalClientsRegistration
{
    private const string Caller = "mobile-gateway";

    internal static void Register(IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("InternalClients:Enabled"))
        {
            return;
        }

        InternalClientRegistration.EnsureDistinctKeys(
            configuration,
            "playback",
            "playlists",
            "discovery",
            "identity");

        InternalClientRegistration.AddProbeClient<PlaybackServiceClient>(
            services,
            configuration,
            Caller,
            "playback",
            (httpClient, settings) => new PlaybackServiceClient(httpClient, settings));

        InternalClientRegistration.AddProbeClient<PlaylistsServiceClient>(
            services,
            configuration,
            Caller,
            "playlists",
            (httpClient, settings) => new PlaylistsServiceClient(httpClient, settings));

        InternalClientRegistration.AddProbeClient<DiscoveryServiceClient>(
            services,
            configuration,
            Caller,
            "discovery",
            (httpClient, settings) => new DiscoveryServiceClient(httpClient, settings));

        InternalClientRegistration.AddProbeClient<IdentityServiceClient>(
            services,
            configuration,
            Caller,
            "identity",
            (httpClient, settings) => new IdentityServiceClient(httpClient, settings));
    }
}
