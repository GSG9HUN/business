using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class IdentityServiceClient(HttpClient http, InternalClientSettings settings)
    : InternalProbeClient(http, settings)
{
}
