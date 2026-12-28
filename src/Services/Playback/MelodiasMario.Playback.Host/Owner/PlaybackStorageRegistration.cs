using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Persistence.AudioEffects;
using MelodiasMario.Playback.Persistence.BotCommands;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Lifecycle;
using MelodiasMario.Playback.Persistence.MusicSettings;
using MelodiasMario.Playback.Persistence.Playback;
using MelodiasMario.Playback.Persistence.Queue;
using MelodiasMario.Playback.Persistence.Status;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Host.Owner;

public static class PlaybackStorageRegistration
{
    public static IServiceCollection AddPlaybackStorage(this IServiceCollection services, string postgresConnectionString)
    {
        return services.AddDbContextFactory<PlaybackDbContext>(options => options.UseNpgsql(postgresConnectionString)
            .AddInterceptors(RecoveryDbMetrics.Instance))
            .AddSingleton<IAudioEffectPresetRepository, FilterPresetRepository>()
            .AddSingleton<IMusicSettingsRepository, GuildMusicControlSettingsRepository>()
            .AddSingleton<IPersistentVoiceRepository, PersistentVoiceRepository>()
            .AddSingleton<IPlaybackGuildInitializer, PlaybackGuildStore>()
            .AddSingleton<IPlaybackView, PlaybackView>()
            .AddSingleton<IPlaybackStateRepository, PlaybackStateRepository>()
            .AddSingleton<QueueClaimService>()
            .AddSingleton<QueueBatchRepository>()
            .AddSingleton<IQueueRepository, QueueRepository>()
            .AddSingleton<IRepeatModeRepository, RepeatListRepository>()
            .AddSingleton<SetRepeatModeUseCase>()
            .AddSingleton<ToggleTrackRepeatUseCase>()
            .AddSingleton<ToggleListRepeatUseCase>()
            .AddSingleton<IDbStatusCheck, DbStatusCheck>()
            .AddSingleton<IGuildBotStatusRepository, GuildBotStatusRepository>()
            .AddSingleton<IBotControlCommandNotifier>(provider => new PostgreSqlBotControlCommandNotifier(postgresConnectionString, provider.GetRequiredService<ILogger<PostgreSqlBotControlCommandNotifier>>()))
            .AddSingleton<IBotControlCommandsRepository, BotControlCommandsRepository<PlaybackDbContext>>();
    }
}
