using DC_bot.Db;
using DC_bot.Entities.GuildBotStatus;
using DC_bot.Entities.Guilds;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Interface.Service.Persistence.MobileAppUserSettings;
using DC_bot.Interface.Service.Persistence.Playback;
using DC_bot.Interface.Service.Persistence.Playlists;
using DC_bot.Interface.Service.Persistence.Status;
using DC_bot.Repositories.BotControl;
using DC_bot.Repositories.Discovery;
using DC_bot.Repositories.GuildBotStatus;
using DC_bot.Repositories.Guilds;
using DC_bot.Repositories.MobileApps;
using DC_bot.Repositories.MobileAppUserSettings;
using DC_bot.Repositories.Playback;
using DC_bot.Repositories.Playlists;
using DC_bot.Repositories.Status;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Persistence.AudioEffects;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Lifecycle;
using MelodiasMario.Playback.Persistence.MusicSettings;
using MelodiasMario.Playback.Persistence.Playback;
using MelodiasMario.Playback.Persistence.Queue;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OwnerPlaylistRepository = MelodiasMario.Playlists.Core.Playlists.IPlaylistRepository;

namespace DC_bot.DependencyInjection;

/// <summary>
/// Composes shared PostgreSQL contexts and repository dependencies for the bot and API.
/// </summary>
public static class PersistenceServiceCollectionExtensions
{

    /// <summary>
    /// Registers PostgreSQL contexts, repository helpers, and shared repository contracts with their runtime lifetimes.
    /// </summary>
    /// <param name = "services">The service collection or provider used at the persistence composition boundary.</param>
    /// <param name = "postgresConnectionString">The PostgreSQL connection string used by the context or dedicated listening connection.</param>
    /// <returns>The mapped, normalized, or configured value described above.</returns>
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, string postgresConnectionString)
    {
        return services.AddDbContextFactory<BotDbContext>(options => options.UseNpgsql(postgresConnectionString))
            .AddSingleton<IAudioEffectPresetRepository>(provider =>
            {
                var factory = provider.GetRequiredService<IDbContextFactory<BotDbContext>>();
                return new FilterPresetRepository<BotDbContext>(factory, (operation, token) =>
                    PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, operation, token));
            })
            .AddSingleton<IMusicSettingsRepository, GuildMusicControlSettingsRepository<BotDbContext>>()
            .AddSingleton<IPersistentVoiceRepository>(provider => new PersistentVoiceRepository<BotDbContext, GuildDataEntity>(
                provider.GetRequiredService<IDbContextFactory<BotDbContext>>(),
                provider.GetRequiredService<IGuildDataRepository>().EnsureGuildExistsAsync))
            .AddSingleton<IGuildDataRepository, GuildDataRepository>()
            .AddSingleton<IPlaybackStateRepository, PlaybackStateRepository>()
            .AddSingleton<QueueClaimService<BotDbContext>>()
            .AddSingleton<QueueBatchRepository<BotDbContext>>()
            .AddSingleton<IQueueRepository, QueueRepository<BotDbContext>>()
            .AddSingleton<IPlaylistRepository, PlaylistRepository>()
            .AddSingleton<IPlaylistTrackRepository, PlaylistTrackRepository>()
            .AddSingleton<OwnerPlaylistRepository, LegacyPlaylistRepository>()
            .AddSingleton<MelodiasMario.Playlists.Core.Playlists.IPlaylistTrackRepository, PlaylistTrackWriter>()
            .AddSingleton<RemovePlaylistTrackUseCase>()
            .AddSingleton<MelodiasMario.Playlists.Core.Playlists.IPlaylistSnapshotRepository, PlaylistSnapshotRepository>()
            .AddSingleton<MelodiasMario.Playlists.Core.Playlists.IPlaylistSnapshotReader>(provider =>
                provider.GetRequiredService<MelodiasMario.Playlists.Core.Playlists.IPlaylistSnapshotRepository>())
            .AddSingleton<CreatePlaylistFromSnapshotUseCase>()
            .AddSingleton<GetPlaylistSnapshotUseCase>()
            .AddSingleton<MelodiasMario.Playback.Core.PlaylistIntegration.IPlaylistClient, LegacyPlaylistClient>()
            .AddSingleton<MelodiasMario.Playback.Core.PlaylistIntegration.UseCases.LoadPlaylistUseCase>()
            .AddSingleton<CreatePlaylistUseCase>()
            .AddSingleton<RenamePlaylistUseCase>()
            .AddSingleton<DeletePlaylistUseCase>()
            .AddSingleton<SetPlaylistArtworkUseCase>()
            .AddSingleton<GetPlaylistsUseCase>()
            .AddSingleton<GetPlaylistMetadataUseCase>()
            .AddSingleton<GetPlaylistTracksUseCase>()
            .AddSingleton<GetPlaylistDetailUseCase>()
            .AddSingleton<IRepeatModeRepository, RepeatListRepository<BotDbContext>>()
            .AddSingleton<SetRepeatModeUseCase>()
            .AddSingleton<ToggleTrackRepeatUseCase>()
            .AddSingleton<ToggleListRepeatUseCase>()
            .AddSingleton<IDbStatusCheck, DbStatusCheck<BotDbContext>>()
            .AddSingleton<MobileAppUserRepository>()
            .AddSingleton<IMobileAppUserRepository>(provider => provider.GetRequiredService<MobileAppUserRepository>())
            .AddSingleton<IMobileRealtimeMembershipRepository, MobileRealtimeMembershipRepository>()
            .AddSingleton<IMobileAppSessionRepository, MobileAppSessionRepository>()
            .AddSingleton<IGuildBotStatusRepository, GuildBotStatusRepository<BotDbContext, GuildBotStatusEntity>>()
            .AddSingleton<IMobileAppUserSettingsRepository, MobileAppUserSettingsRepository>()
            .AddSingleton<IBotControlCommandNotifier>(provider => new PostgreSqlBotControlCommandNotifier(postgresConnectionString, provider.GetRequiredService<ILogger<PostgreSqlBotControlCommandNotifier>>()))
            .AddSingleton<IBotControlCommandsRepository, BotControlCommandsRepository<BotDbContext>>();
    }
}
