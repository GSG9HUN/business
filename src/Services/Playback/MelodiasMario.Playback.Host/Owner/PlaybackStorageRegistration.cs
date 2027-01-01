using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Persistence.Database;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Composes the owner database with the application's playback workflows.</summary>
public static class PlaybackStorageRegistration
{
    /// <summary>Shares the same state and repeat adapters between Discord and internal HTTP reads.</summary>
    public static IServiceCollection AddPlaybackStorage(this IServiceCollection services, string postgresConnectionString)
    {
        return services.AddPlaybackDatabase(postgresConnectionString)
            .AddSingleton<SetRepeatModeUseCase>()
            .AddSingleton<ToggleTrackRepeatUseCase>()
            .AddSingleton<ToggleListRepeatUseCase>()
            .AddSingleton<IPlaybackView, PlaybackView>();
    }
}
