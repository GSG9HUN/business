using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Switches the transport as a unit. Never fall back to a second writer on an uncertain response.</summary>
public static class PlaylistClientRegistration
{
    public static IServiceCollection ConfigurePlaylistTransport(this IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("PlaylistSnapshots:RemoteEnabled"))
        {
            return services;
        }

        var settings = InternalClientSettings.Read(configuration, "playback", "playlists");
        services.RemoveAll<IPlaylistClient>();
        services.AddHttpClient("playlist-snapshots", client => client.Timeout = TimeSpan.FromSeconds(5))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = TimeSpan.FromSeconds(3)
            })
            .RedactLoggedHeaders(_ => true)
            .AddTypedClient<IPlaylistClient>((client, _) => new PlaylistServiceClient(client, settings));

        return services;
    }
}
