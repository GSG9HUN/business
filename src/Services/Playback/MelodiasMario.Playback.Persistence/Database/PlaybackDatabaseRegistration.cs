using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Persistence.AudioEffects;
using MelodiasMario.Playback.Persistence.BotCommands;
using MelodiasMario.Playback.Persistence.Lifecycle;
using MelodiasMario.Playback.Persistence.Messaging;
using MelodiasMario.Playback.Persistence.MusicSettings;
using MelodiasMario.Playback.Persistence.Playback;
using MelodiasMario.Playback.Persistence.Queue;
using MelodiasMario.Playback.Persistence.Status;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>Registers the database adapters without exposing EF configuration to the runtime.</summary>
public static class PlaybackDatabaseRegistration
{
    /// <summary>Provides the command-only context and consistent outbox reader to the HTTP host.</summary>
    public static IServiceCollection AddPlaybackCommandStorage(this IServiceCollection services, string connection)
    {
        return services.AddDbContextFactory<PlaybackCommandDbContext>(options => options.UseNpgsql(connection))
            .AddSingleton<IPremiumGrantRepository, PremiumGrantRepository>()
            .AddSingleton<IBotControlCommandsRepository, BotControlCommandsRepository<PlaybackCommandDbContext>>()
            .AddSingleton<IPlaybackEventReader, PlaybackEventReader<PlaybackCommandDbContext>>();
    }

    /// <summary>Provides the full owner model to the Discord runtime.</summary>
    public static IServiceCollection AddPlaybackDatabase(this IServiceCollection services, string postgresConnectionString)
    {
        return services.AddDbContextFactory<PlaybackDbContext>(options => options.UseNpgsql(postgresConnectionString)
            .AddInterceptors(RecoveryDbMetrics.Instance))
            .AddSingleton<IAudioEffectPresetRepository, FilterPresetRepository>()
            .AddSingleton<IMusicSettingsRepository, GuildMusicControlSettingsRepository>()
            .AddSingleton<IPersistentVoiceRepository, PersistentVoiceRepository>()
            .AddSingleton<IPlaybackGuildInitializer, PlaybackGuildStore>()
            .AddSingleton<IPlaybackStateReader, PlaybackStateReader>()
            .AddSingleton<IPlaybackStateRepository, PlaybackStateRepository>()
            .AddSingleton<QueueClaimService>()
            .AddSingleton<QueueBatchRepository>()
            .AddSingleton<IQueueRepository, QueueRepository>()
            .AddSingleton<IRepeatModeRepository, RepeatListRepository>()
            .AddSingleton<IDbStatusCheck, DbStatusCheck>()
            .AddSingleton<IGuildBotStatusRepository, GuildBotStatusRepository>()
            .AddSingleton<IBotControlCommandNotifier>(provider => new PostgreSqlBotControlCommandNotifier(
                postgresConnectionString,
                provider.GetRequiredService<ILogger<PostgreSqlBotControlCommandNotifier>>()
            ))
            .AddSingleton<IBotControlCommandsRepository, BotControlCommandsRepository<PlaybackDbContext>>();
    }
}
