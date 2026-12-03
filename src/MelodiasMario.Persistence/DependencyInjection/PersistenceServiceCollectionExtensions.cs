using MelodiasMario.Application.Queue.Ports;
using MelodiasMario.Application.Discovery.Ports;
using MelodiasMario.Db;
using MelodiasMario.Interface.Service.Persistence.BotControl;
using MelodiasMario.Interface.Service.Persistence.Filters;
using MelodiasMario.Interface.Service.Persistence.GuildBotStatus;
using MelodiasMario.Interface.Service.Persistence.Guilds;
using MelodiasMario.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Interface.Service.Persistence.MobileAppUserSettings;
using MelodiasMario.Interface.Service.Persistence.MusicControl;
using MelodiasMario.Interface.Service.Persistence.Playback;
using MelodiasMario.Interface.Service.Persistence.Playlists;
using MelodiasMario.Interface.Service.Persistence.Queue;
using MelodiasMario.Interface.Service.Persistence.Status;
using MelodiasMario.Repositories.BotControl;
using MelodiasMario.Repositories.Discovery;
using MelodiasMario.Repositories.Filters;
using MelodiasMario.Repositories.GuildBotStatus;
using MelodiasMario.Repositories.Guilds;
using MelodiasMario.Repositories.MobileApps;
using MelodiasMario.Repositories.MobileAppUserSettings;
using MelodiasMario.Repositories.MusicControl;
using MelodiasMario.Repositories.Playback;
using MelodiasMario.Repositories.Playlists;
using MelodiasMario.Repositories.Queue;
using MelodiasMario.Repositories.Status;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.DependencyInjection;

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
            .AddSingleton<IFilterPresetRepository, FilterPresetRepository>()
            .AddSingleton<IFavoriteRepository, FavoriteRepository>()
            .AddSingleton<IDiscoverySettingsRepository, DiscoverySettingsRepository>()
            .AddSingleton<IGuildMusicControlSettingsRepository, GuildMusicControlSettingsRepository>()
            .AddSingleton<IGuildDataRepository, GuildDataRepository>()
            .AddSingleton<IPlaybackStateRepository, PlaybackStateRepository>()
            .AddSingleton<QueueClaimService>()
            .AddSingleton<QueueBatchRepository>()
            .AddSingleton<QueueRepository>(provider => new QueueRepository(
                provider.GetRequiredService<IDbContextFactory<BotDbContext>>(),
                provider.GetRequiredService<QueueClaimService>(),
                provider.GetRequiredService<QueueBatchRepository>()
            ))
            .AddSingleton<IQueueRepository>(provider => provider.GetRequiredService<QueueRepository>())
            .AddSingleton<IQueueReader>(provider => provider.GetRequiredService<QueueRepository>())
            .AddSingleton<IPlaylistRepository, PlaylistRepository>()
            .AddSingleton<IPlaylistTrackRepository, PlaylistTrackRepository>()
            .AddSingleton<IRepeatListRepository, RepeatListRepository>()
            .AddSingleton<IDbStatusCheck, DbStatusCheck>()
            .AddSingleton<IMobileAppUserRepository, MobileAppUserRepository>()
            .AddSingleton<IMobileRealtimeMembershipRepository, MobileRealtimeMembershipRepository>()
            .AddSingleton<IMobileAppSessionRepository, MobileAppSessionRepository>()
            .AddSingleton<IGuildBotStatusRepository, GuildBotStatusRepository>()
            .AddSingleton<IMobileAppUserSettingsRepository, MobileAppUserSettingsRepository>()
            .AddSingleton<IBotControlCommandNotifier>(provider => new PostgreSqlBotControlCommandNotifier(postgresConnectionString, provider.GetRequiredService<ILogger<PostgreSqlBotControlCommandNotifier>>()))
            .AddSingleton<IBotControlCommandsRepository, BotControlCommandsRepository>();
    }
}
