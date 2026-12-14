using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Infrastructure.Clients.Playlists;

public static class PlaylistOwnerRegistration
{
    public static IServiceCollection AddPlaylistOwnerClient(this IServiceCollection services, IConfiguration configuration)
    {
        var mobile = InternalClientSettings.Read(configuration, "playback-mobile", "playlists", "mobile-playlists");
        var discord = InternalClientSettings.Read(configuration, "playback", "playlists");

        if (configuration["InternalClients:playlists:Key"] == configuration["InternalClients:mobile-playlists:Key"])
        {
            throw new InvalidOperationException("Queued mobile and live Discord calls need distinct signing keys.");
        }

        if (discord.BaseAddress != mobile.BaseAddress)
        {
            throw new InvalidOperationException("All playlist operations must use the same owner.");
        }

        services.AddHttpClient("playlist-owner", client => client.Timeout = TimeSpan.FromSeconds(5))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = TimeSpan.FromSeconds(3)
            })
            .RedactLoggedHeaders(_ => true);
        services.AddSingleton(provider => new PlaylistTransport(provider.GetRequiredService<IHttpClientFactory>(), mobile, discord));
        services.AddSingleton<IPlaylistCommandRecovery, PlaylistCommandRecovery>();
        services.AddSingleton<IPlaylistClient>(provider => provider.GetRequiredService<PlaylistTransport>());
        return services;
    }
}
