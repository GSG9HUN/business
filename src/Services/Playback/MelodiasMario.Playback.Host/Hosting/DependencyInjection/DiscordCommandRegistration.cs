using DC_bot.Commands.SlashCommands.Music;
using DC_bot.Commands.SlashCommands.Playlist;
using DC_bot.Commands.SlashCommands.Queue;
using DC_bot.Commands.SlashCommands.Utility;
using DC_bot.Commands.TextCommands.Utility;
using DC_bot.Interface;
using DC_bot.Interface.Service.SlashCommands;
using DC_bot.Service.SlashCommands;
using DC_bot.Wrapper.SlashCommands;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

public static class DiscordCommandRegistration
{
    private static readonly Type[] SlashCommands =
    [
        typeof(PingSlashCommand),
        typeof(HelpSlashCommand),
        typeof(TagSlashCommand),
        typeof(JoinSlashCommand),
        typeof(PlaySlashCommand),
        typeof(SkipSlashCommand),
        typeof(MusicConfigSlashCommand),
        typeof(MusicStatusSlashCommand),
        typeof(PreviousSlashCommand),
        typeof(PauseSlashCommand),
        typeof(ResumeSlashCommand),
        typeof(LeaveSlashCommand),
        typeof(NowPlayingSlashCommand),
        typeof(VolumeSlashCommand),
        typeof(SeekSlashCommand),
        typeof(ForwardSlashCommand),
        typeof(RewindSlashCommand),
        typeof(RestartSlashCommand),
        typeof(FiltersSlashCommand),
        typeof(BassBoostSlashCommand),
        typeof(SpeedSlashCommand),
        typeof(RemoveSlashCommand),
        typeof(MoveSlashCommand),
        typeof(SkipToSlashCommand),
        typeof(QueueFindSlashCommand),
        typeof(PlayNextSlashCommand),
        typeof(LyricsSlashCommand),
        typeof(FavoriteSlashCommand),
        typeof(RecommendationsSlashCommand),
        typeof(AutoplaySlashCommand),
        typeof(SearchPickerSlashCommand),
        typeof(KaraokeSlashCommand),
        typeof(PitchSlashCommand),
        typeof(QueueSlashCommand),
        typeof(HistorySlashCommand),
        typeof(ShuffleSlashCommand),
        typeof(RepeatSlashCommand),
        typeof(LanguageSlashCommand),
        typeof(ClearSlashCommand),
        typeof(PlaylistSlashCommand),
        typeof(TwentyFourSevenSlashCommand),
    ];

    public static IServiceCollection AddDiscordCommands(this IServiceCollection services)
    {
        services.AddSingleton<HelpUseCase>()
            .AddSingleton<PingUseCase>()
            .AddSingleton<TagUseCase>()
            .AddSingleton<ICommand, HelpCommand>()
            .AddSingleton<ICommand, PingCommand>()
            .AddSingleton<ICommand, TagCommand>()
            .AddSingleton<ISlashCommandExecutor, SlashCommandExecutor>()
            .AddSingleton<ISlashInteractionContextFactory, SlashInteractionContextFactory>();

        foreach (var type in SlashCommands)
        {
            services.AddTransient(type);
        }

        return services.AddCommandsExtension((_, extension) =>
        {
            extension.AddCommands(SlashCommands);
            extension.AddProcessor(new SlashCommandProcessor());
        }, new CommandsConfiguration { RegisterDefaultCommandProcessors = false });
    }
}
