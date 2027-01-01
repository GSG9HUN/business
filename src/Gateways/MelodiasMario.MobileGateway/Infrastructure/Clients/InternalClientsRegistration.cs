using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>Registers the authenticated service clients used by the mobile gateway.</summary>
internal static class InternalClientsRegistration
{
    internal static void Register(IServiceCollection services, IConfiguration configuration)
    {
        InternalClientRegistration.EnsureDistinctKeys(
            configuration,
            InternalServiceNames.Playback,
            InternalServiceNames.Playlists,
            InternalServiceNames.Discovery,
            InternalServiceNames.Identity);

        PlaybackCommandClient.Register(services, configuration);
        InternalClientRegistration.AddProbeClient<PlaybackServiceClient>(
            services,
            configuration,
            InternalServiceNames.MobileGateway,
            InternalServiceNames.Playback,
            (httpClient, internalClientSettings) => new PlaybackServiceClient(httpClient, internalClientSettings));

        InternalClientRegistration.AddProbeClient<PlaylistsServiceClient>(
            services,
            configuration,
            InternalServiceNames.MobileGateway,
            InternalServiceNames.Playlists,
            (httpClient, internalClientSettings) => new PlaylistsServiceClient(httpClient, internalClientSettings));

        InternalClientRegistration.AddProbeClient<DiscoveryServiceClient>(
            services,
            configuration,
            InternalServiceNames.MobileGateway,
            InternalServiceNames.Discovery,
            (httpClient, internalClientSettings) => new DiscoveryServiceClient(httpClient, internalClientSettings));

        InternalClientRegistration.AddProbeClient<IdentityServiceClient>(
            services,
            configuration,
            InternalServiceNames.MobileGateway,
            InternalServiceNames.Identity,
            (httpClient, internalClientSettings) => new IdentityServiceClient(httpClient, internalClientSettings));
    }
}
