using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class PlaybackServiceClient : InternalProbeClient
{
    public PlaybackServiceClient(HttpClient httpClient, InternalClientSettings settings)
        : base(httpClient, settings)
    {
    }
}
