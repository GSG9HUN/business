using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class PlaylistsServiceClient(HttpClient http, InternalClientSettings settings)
    : InternalProbeClient(http, settings)
{
}
