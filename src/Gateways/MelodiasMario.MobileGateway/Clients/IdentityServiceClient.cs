using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class IdentityServiceClient : InternalProbeClient
{
    public IdentityServiceClient(HttpClient httpClient, InternalClientSettings settings)
        : base(httpClient, settings)
    {
    }
}
