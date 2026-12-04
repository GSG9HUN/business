using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

internal static class InternalClientsRegistration
{
    internal static void Register(IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("InternalClients:Enabled"))
            return;

        InternalClientRegistration.EnsureDistinctKeys(configuration, "playback", "playlists", "discovery", "identity");

        InternalClientRegistration.AddProbeClient<PlaybackServiceClient>(services, configuration,
            "mobile-gateway", "playback", (http, settings) => new PlaybackServiceClient(http, settings));
        InternalClientRegistration.AddProbeClient<PlaylistsServiceClient>(services, configuration,
            "mobile-gateway", "playlists", (http, settings) => new PlaylistsServiceClient(http, settings));
        InternalClientRegistration.AddProbeClient<DiscoveryServiceClient>(services, configuration,
            "mobile-gateway", "discovery", (http, settings) => new DiscoveryServiceClient(http, settings));
        InternalClientRegistration.AddProbeClient<IdentityServiceClient>(services, configuration,
            "mobile-gateway", "identity", (http, settings) => new IdentityServiceClient(http, settings));
    }
}
