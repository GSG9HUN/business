using DC_bot.Configurations.BotControl;
using DC_bot.Configurations.Discovery;
using DC_bot.Configurations.Filters;
using DC_bot.Configurations.GuildBotStatus;
using DC_bot.Configurations.Guilds;
using DC_bot.Configurations.MusicControl;
using DC_bot.Configurations.Playback;
using DC_bot.Configurations.Queue;
using DC_bot.Entities.BotControl;
using DC_bot.Entities.Discovery;
using DC_bot.Entities.Filters;
using DC_bot.Entities.GuildBotStatus;
using DC_bot.Entities.Guilds;
using DC_bot.Entities.MusicControl;
using DC_bot.Entities.Playback;
using DC_bot.Entities.Queue;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>Maps only the tables owned by playback_db. Provisioned from the versioned SQL baseline.</summary>
public sealed class PlaybackDbContext(DbContextOptions<PlaybackDbContext> options) : DbContext(options), IQueueDbContext
{
    public DbSet<GuildMusicControlSettingsEntity> GuildMusicControlSettings => Set<GuildMusicControlSettingsEntity>();
    public DbSet<PlaybackGuild> GuildData => Set<PlaybackGuild>();
    public DbSet<GuildPlaybackStateEntity> GuildPlaybackStates => Set<GuildPlaybackStateEntity>();
    public DbSet<GuildQueueItemEntity> GuildQueueItems => Set<GuildQueueItemEntity>();
    public DbSet<PlaybackBatchEntity> PlaybackBatches => Set<PlaybackBatchEntity>();
    public DbSet<PlaybackBatchItemEntity> PlaybackBatchItems => Set<PlaybackBatchItemEntity>();
    public DbSet<GuildRepeatListItemEntity> GuildRepeatListItems => Set<GuildRepeatListItemEntity>();
    public DbSet<BotControlCommandEntity> BotControlCommands => Set<BotControlCommandEntity>();
    public DbSet<GuildBotStatusEntity> GuildBotStatus => Set<GuildBotStatusEntity>();
    public DbSet<GuildMusicSettingsEntity> GuildMusicSettings => Set<GuildMusicSettingsEntity>();
    public DbSet<FilterPresetEntity> FilterPresets => Set<FilterPresetEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new GuildDataConfiguration<PlaybackGuild>());
        modelBuilder.ApplyConfiguration(new GuildPlaybackStateConfiguration<PlaybackGuild>());
        modelBuilder.ApplyConfiguration(new GuildQueueItemConfiguration<PlaybackGuild>());
        modelBuilder.ApplyConfiguration(new PlaybackBatchConfiguration<PlaybackGuild>());
        modelBuilder.ApplyConfiguration(new PlaybackBatchItemConfiguration());
        modelBuilder.ApplyConfiguration(new GuildRepeatListItemConfiguration<PlaybackGuild>());
        modelBuilder.ApplyConfiguration(new BotControlCommandsConfiguration());
        modelBuilder.ApplyConfiguration(new GuildBotStatusConfiguration<PlaybackGuild>());
        modelBuilder.ApplyConfiguration(new GuildMusicSettingsConfiguration());
        modelBuilder.ApplyConfiguration(new GuildMusicControlSettingsConfiguration());
        modelBuilder.ApplyConfiguration(new FilterPresetConfiguration());
    }

    public async Task EnsureGuildExistsAsync(ulong guildId, CancellationToken cancellationToken)
    {
        if (await GuildData.AnyAsync(guild => guild.GuildId == guildId, cancellationToken))
        {
            return;
        }

        GuildData.Add(new PlaybackGuild { GuildId = guildId, UpdatedAtUtc = DateTimeOffset.UtcNow });
        await PostgreSqlConcurrencyHelper.SaveChangesIgnoringUniqueViolationAsync(this, cancellationToken);
    }

    public Task<bool> IsPremiumAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return GuildData.AnyAsync(guild => guild.GuildId == guildId && guild.IsPremium
            && (guild.PremiumUntilUtc == null || guild.PremiumUntilUtc > now), cancellationToken);
    }
}
