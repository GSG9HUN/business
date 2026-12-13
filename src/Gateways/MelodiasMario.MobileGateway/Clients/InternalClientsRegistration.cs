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

        PlaybackCommandClient.Register(services, configuration);
        InternalClientRegistration.AddProbeClient<PlaybackServiceClient>(
            services,
            configuration,
            Caller,
            "playback",
            (httpClient, internalClientSettings) => new PlaybackServiceClient(httpClient, internalClientSettings));

        InternalClientRegistration.AddProbeClient<PlaylistsServiceClient>(
            services,
            configuration,
            Caller,
            "playlists",
            (httpClient, internalClientSettings) => new PlaylistsServiceClient(httpClient, internalClientSettings));

        InternalClientRegistration.AddProbeClient<DiscoveryServiceClient>(
            services,
            configuration,
            Caller,
            "discovery",
            (httpClient, internalClientSettings) => new DiscoveryServiceClient(httpClient, internalClientSettings));

        InternalClientRegistration.AddProbeClient<IdentityServiceClient>(
            services,
            configuration,
            Caller,
            "identity",
            (httpClient, internalClientSettings) => new IdentityServiceClient(httpClient, internalClientSettings));
    }
}
