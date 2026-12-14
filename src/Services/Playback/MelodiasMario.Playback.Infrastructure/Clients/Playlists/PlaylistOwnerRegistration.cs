using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot.Repositories.Playlists.Remote;

public static class PlaylistOwnerRegistration
{
    public static IServiceCollection AddPlaylistOwnerClient(this IServiceCollection services, IConfiguration configuration, bool mobileApi)
    {
        if (configuration.GetValue<bool>("PlaylistSnapshots:RemoteEnabled"))
        {
            throw new InvalidOperationException("Disable the snapshot-only switch before enabling the full playlist owner.");
        }

        var mobile = InternalClientSettings.Read(configuration, mobileApi ? "mobile-gateway" : "playback-mobile", "playlists",
            mobileApi ? "playlists" : "mobile-playlists");
        var discord = mobileApi ? null : InternalClientSettings.Read(configuration, "playback", "playlists");

        if (discord is not null && configuration["InternalClients:playlists:Key"] == configuration["InternalClients:mobile-playlists:Key"])
        {
            throw new InvalidOperationException("Queued mobile and live Discord calls need distinct signing keys.");
        }

        if (discord is not null && discord.BaseAddress != mobile.BaseAddress)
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
        if (!mobileApi)
        {
            services.AddSingleton<IPlaylistCommandRecovery, PlaylistCommandRecovery>();
        }

        services.AddSingleton<IPlaylistClient>(provider => provider.GetRequiredService<PlaylistTransport>());
        return services;
    }
}
