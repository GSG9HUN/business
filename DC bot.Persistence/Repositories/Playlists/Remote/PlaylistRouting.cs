using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Infrastructure.Clients;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DC_bot.Repositories.Playlists.Remote;

public static class PlaylistRouting
{
    public static IServiceCollection ConfigurePlaylistOwner(this IServiceCollection services, IConfiguration configuration, bool mobileApi)
    {
        if (!configuration.GetValue<bool>("PlaylistOwner:RemoteEnabled"))
        {
            return services.ConfigurePlaylistTransport(configuration);
        }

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

        services.RemoveAll<Interface.Service.Persistence.Playlists.IPlaylistRepository>();
        services.RemoveAll<Interface.Service.Persistence.Playlists.IPlaylistTrackRepository>();
        services.RemoveAll<IPlaylistSnapshotReader>();
        services.RemoveAll<IPlaylistSnapshotRepository>();
        services.RemoveAll<CreatePlaylistFromSnapshotUseCase>();
        services.RemoveAll<GetPlaylistSnapshotUseCase>();
        services.RemoveAll<IPlaylistClient>();
        services.RemoveAll<IPlaylistRepository>();
        services.RemoveAll<IPlaylistTrackRepository>();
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
        services.AddSingleton<IPlaylistRepository, RemotePlaylistRepository>();
        return services.AddSingleton<IPlaylistTrackRepository, RemotePlaylistTrackRepository>();
    }
}
