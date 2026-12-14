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

        services.RemoveAll<IPlaylistSnapshotReader>();
        services.RemoveAll<IPlaylistSnapshotRepository>();
        services.RemoveAll<CreatePlaylistFromSnapshotUseCase>();
        services.RemoveAll<GetPlaylistSnapshotUseCase>();
        services.RemoveAll<IPlaylistClient>();
        services.RemoveAll<IPlaylistRepository>();
        services.RemoveAll<IPlaylistTrackRepository>();
        services.AddPlaylistOwnerClient(configuration, mobileApi);
        services.AddSingleton<IPlaylistRepository, RemotePlaylistRepository>();
        return services.AddSingleton<IPlaylistTrackRepository, RemotePlaylistTrackRepository>();
    }
}
