using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Features.AudioEffects.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Discovery.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Guilds.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Lifecycle.Commands;
using MelodiasMario.Playback.Host.Discord.Features.MusicSettings.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Playlists.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Queue.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Search.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Utility.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;

namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

/// <summary>
/// Registers the command runtime dependencies at the composition root.
/// </summary>
public static class CommandServiceCollectionExtensions
{

    /// <summary>
    /// Registers the command services dependencies with the shared service collection.
    /// </summary>
    /// <param name="services">The services supplied for this operation.</param>
    /// <returns>The service collection with these registrations, allowing further composition.</returns>
    public static IServiceCollection AddCommandServices(this IServiceCollection services)
    {
        return services.AddCommandUseCases()
            .AddTextCommands()
            .AddSlashCommands();
    }

    /// <summary>
    /// Registers the text commands dependencies with the shared service collection.
    /// </summary>
    /// <param name="services">The services supplied for this operation.</param>
    /// <returns>The service collection with these registrations, allowing further composition.</returns>
    private static IServiceCollection AddTextCommands(this IServiceCollection services)
    {
        return services.AddSingleton<ICommand, HelpCommand>()
            .AddSingleton<ICommand, PingCommand>()
            .AddSingleton<ICommand, TagCommand>()
            .AddSingleton<ICommand, JoinCommand>()
            .AddSingleton<ICommand, PlayCommand>()
            .AddSingleton<ICommand, SkipCommand>()
            .AddSingleton<ICommand, MusicConfigCommand>()
            .AddSingleton<ICommand, MusicStatusCommand>()
            .AddSingleton<ICommand, PreviousCommand>()
            .AddSingleton<ICommand, ClearCommand>()
            .AddSingleton<ICommand, LeaveCommand>()
            .AddSingleton<ICommand, PauseCommand>()
            .AddSingleton<ICommand, ResumeCommand>()
            .AddSingleton<ICommand, NowPlayingCommand>()
            .AddSingleton<ICommand, VolumeCommand>()
            .AddSingleton<ICommand, SeekCommand>()
            .AddSingleton<ICommand, ForwardCommand>()
            .AddSingleton<ICommand, RewindCommand>()
            .AddSingleton<ICommand, RestartCommand>()
            .AddSingleton<ICommand, FiltersCommand>()
            .AddSingleton<ICommand, BassBoostCommand>()
            .AddSingleton<ICommand, SpeedCommand>()
            .AddSingleton<ICommand, RemoveCommand>()
            .AddSingleton<ICommand, MoveCommand>()
            .AddSingleton<ICommand, SkipToCommand>()
            .AddSingleton<ICommand, QueueFindCommand>()
            .AddSingleton<ICommand, PlayNextCommand>()
            .AddSingleton<ICommand, LyricsCommand>()
            .AddSingleton<ICommand, FavoriteCommand>()
            .AddSingleton<ICommand, RecommendationsCommand>()
            .AddSingleton<ICommand, AutoplayCommand>()
            .AddSingleton<ICommand, SearchPickerCommand>()
            .AddSingleton<ICommand, KaraokeCommand>()
            .AddSingleton<ICommand, PitchCommand>()
            .AddSingleton<ICommand, RepeatCommand>()
            .AddSingleton<ICommand, ShuffleCommand>()
            .AddSingleton<ICommand, LanguageCommand>()
            .AddSingleton<ICommand, QueueCommand>()
            .AddSingleton<ICommand, HistoryCommand>()
            .AddSingleton<ICommand, TwentyFourSevenCommand>()
            .AddSingleton<ICommand, CreatePlaylistCommand>()
            .AddSingleton<ICommand, ImportPlaylistCommand>()
            .AddSingleton<ICommand, DeletePlaylistCommand>()
            .AddSingleton<ICommand, AddSongToPlaylistCommand>()
            .AddSingleton<ICommand, RemoveSongFromPlaylistCommand>()
            .AddSingleton<ICommand, ListPlaylistsCommand>()
            .AddSingleton<ICommand, ViewPlaylistCommand>()
            .AddSingleton<ICommand, RenamePlaylistCommand>()
            .AddSingleton<ICommand, LoadPlaylistCommand>()
            .AddSingleton<ICommand, RepeatListCommand>();
    }

    private static IServiceCollection AddCommandUseCases(this IServiceCollection services)
    {
        return services.AddSingleton<HelpUseCase>()
            .AddSingleton<PingUseCase>()
            .AddSingleton<TagUseCase>();
    }
}
