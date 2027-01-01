using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class DiscoveryServiceClient : InternalProbeClient
{
    public DiscoveryServiceClient(HttpClient httpClient, InternalClientSettings internalClientSettings)
        : base(httpClient, internalClientSettings)
    {
    }
}
