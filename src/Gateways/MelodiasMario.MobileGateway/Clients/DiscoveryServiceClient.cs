using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class DiscoveryServiceClient(HttpClient http, InternalClientSettings settings)
    : InternalProbeClient(http, settings)
{
}
