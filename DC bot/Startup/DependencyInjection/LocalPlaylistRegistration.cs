using DC_bot.Interface.Service.Music.PlaylistServiceInterface;
using DC_bot.Service.Music.PlaylistService;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.DependencyInjection;

namespace DC_bot.Startup.DependencyInjection;

internal static class LocalPlaylistRegistration
{
    public static IServiceCollection AddCompatibilityPlaylists(this IServiceCollection services) =>
        services
            .AddSingleton<OwnerTrackProvider>()
            .AddSingleton<PlaylistTrackDisplayMapper>()
            .AddSingleton<PlaylistQueryService>()
            .AddSingleton(provider => new PlaylistMutationService(
                provider.GetRequiredService<RenamePlaylistUseCase>(),
                provider.GetRequiredService<DeletePlaylistUseCase>(),
                provider.GetRequiredService<CreatePlaylistUseCase>(),
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PlaylistService>>()))
            .AddSingleton<MelodiasMario.Playlists.Core.Playlists.IPlaylistTrackProvider, LavalinkPlaylistTrackProvider>()
            .AddSingleton<AddPlaylistTrackUseCase>()
            .AddSingleton<ImportPlaylistUseCase>()
            .AddSingleton<PlaylistTrackMutationService>()
            .AddSingleton<IPlaylistService>(provider => new PlaylistService(provider.GetRequiredService<PlaylistQueryService>(), provider.GetRequiredService<PlaylistMutationService>(), provider.GetRequiredService<PlaylistTrackMutationService>()))
            .AddSingleton<IQueuedPlaylistWriter>(provider => provider.GetRequiredService<PlaylistTrackMutationService>());
}
