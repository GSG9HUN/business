using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Persistence.AudioEffects;
using MelodiasMario.Playback.Persistence.BotCommands;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Lifecycle;
using MelodiasMario.Playback.Persistence.MusicSettings;
using MelodiasMario.Playback.Persistence.Playback;
using MelodiasMario.Playback.Persistence.Queue;
using MelodiasMario.Playback.Persistence.Status;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Owner;

public static class PlaybackStorageRegistration
{
    public static IServiceCollection AddPlaybackStorage(this IServiceCollection services, string postgresConnectionString)
    {
        return services.AddDbContextFactory<PlaybackDbContext>(options => options.UseNpgsql(postgresConnectionString))
            .AddSingleton<IAudioEffectPresetRepository>(provider =>
            {
                var factory = provider.GetRequiredService<IDbContextFactory<PlaybackDbContext>>();
                return new FilterPresetRepository<PlaybackDbContext>(factory, (operation, token) =>
                    PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, operation, token));
            })
            .AddSingleton<IMusicSettingsRepository, GuildMusicControlSettingsRepository<PlaybackDbContext>>()
            .AddSingleton<IPersistentVoiceRepository>(provider => new PersistentVoiceRepository<PlaybackDbContext, PlaybackGuild>(
                provider.GetRequiredService<IDbContextFactory<PlaybackDbContext>>(),
                provider.GetRequiredService<IPlaybackGuildInitializer>().EnsureGuildExistsAsync))
            .AddSingleton<IPlaybackGuildInitializer, PlaybackGuildStore>()
            .AddSingleton<IPlaybackView, PlaybackView<PlaybackDbContext>>()
            .AddSingleton<IPlaybackStateRepository, PlaybackStateRepository<PlaybackDbContext>>()
            .AddSingleton<QueueClaimService<PlaybackDbContext>>()
            .AddSingleton<QueueBatchRepository<PlaybackDbContext>>()
            .AddSingleton<IQueueRepository, QueueRepository<PlaybackDbContext>>()
            .AddSingleton<IRepeatModeRepository, RepeatListRepository<PlaybackDbContext>>()
            .AddSingleton<SetRepeatModeUseCase>()
            .AddSingleton<ToggleTrackRepeatUseCase>()
            .AddSingleton<ToggleListRepeatUseCase>()
            .AddSingleton<IDbStatusCheck, DbStatusCheck<PlaybackDbContext>>()
            .AddSingleton<IGuildBotStatusRepository, GuildBotStatusRepository<PlaybackDbContext, GuildBotStatusEntity>>()
            .AddSingleton<IBotControlCommandNotifier>(provider => new PostgreSqlBotControlCommandNotifier(postgresConnectionString, provider.GetRequiredService<ILogger<PostgreSqlBotControlCommandNotifier>>()))
            .AddSingleton<IBotControlCommandsRepository, BotControlCommandsRepository<PlaybackDbContext>>();
    }
}
