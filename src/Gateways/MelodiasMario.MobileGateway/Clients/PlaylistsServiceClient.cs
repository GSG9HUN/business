using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class PlaylistsServiceClient : InternalProbeClient
{
    public PlaylistsServiceClient(HttpClient httpClient, InternalClientSettings settings)
        : base(httpClient, settings)
    {
    }
}
