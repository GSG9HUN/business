using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class PlaybackServiceClient : InternalProbeClient
{
    public PlaybackServiceClient(HttpClient httpClient, InternalClientSettings internalClientSettings)
        : base(httpClient, internalClientSettings)
    {
    }
}
