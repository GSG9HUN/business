using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class DiscoveryServiceClient : InternalProbeClient
{
    public DiscoveryServiceClient(HttpClient httpClient, InternalClientSettings settings)
        : base(httpClient, settings)
    {
    }
}
