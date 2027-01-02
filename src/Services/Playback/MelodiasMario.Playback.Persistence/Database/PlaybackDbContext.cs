using MelodiasMario.Playback.Persistence.AudioEffects;
using MelodiasMario.Playback.Persistence.BotCommands;
using MelodiasMario.Playback.Persistence.Database.Configurations;
using MelodiasMario.Playback.Persistence.MusicSettings;
using MelodiasMario.Playback.Persistence.Queue.Entities;
using MelodiasMario.Playback.Persistence.Status;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>Maps only the tables owned by playback_db. Provisioned from the versioned SQL baseline.</summary>
public sealed class PlaybackDbContext(DbContextOptions<PlaybackDbContext> options) : DbContext(options)
{
    public DbSet<GuildMusicControlSettingsEntity> GuildMusicControlSettings => Set<GuildMusicControlSettingsEntity>();
    public DbSet<PlaybackGuild> GuildData => Set<PlaybackGuild>();
    public DbSet<GuildPlaybackStateEntity> GuildPlaybackStates => Set<GuildPlaybackStateEntity>();
    public DbSet<GuildQueueItemEntity> GuildQueueItems => Set<GuildQueueItemEntity>();
    public DbSet<PlaybackBatchEntity> PlaybackBatches => Set<PlaybackBatchEntity>();
    public DbSet<PlaybackBatchItemEntity> PlaybackBatchItems => Set<PlaybackBatchItemEntity>();
    public DbSet<BotControlCommandEntity> BotControlCommands => Set<BotControlCommandEntity>();
    public DbSet<GuildBotStatusEntity> GuildBotStatus => Set<GuildBotStatusEntity>();
    public DbSet<GuildMusicSettingsEntity> GuildMusicSettings => Set<GuildMusicSettingsEntity>();
    public DbSet<FilterPresetEntity> FilterPresets => Set<FilterPresetEntity>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigurePostgreSql();
        modelBuilder.ApplyConfiguration(new SchemaMigrationConfiguration());
        modelBuilder.ApplyConfiguration(new GuildDataConfiguration());
        modelBuilder.ApplyConfiguration(new LavalinkOwnerConfiguration());
        modelBuilder.ApplyConfiguration(new GuildPlaybackStateConfiguration());
        modelBuilder.ApplyConfiguration(new GuildQueueItemConfiguration());
        modelBuilder.ApplyConfiguration(new PlaybackBatchConfiguration());
        modelBuilder.ApplyConfiguration(new PlaybackBatchItemConfiguration());
        modelBuilder.ApplyConfiguration(new BotControlCommandsConfiguration());
        modelBuilder.ApplyConfiguration(new PlaybackStreamConfiguration());
        modelBuilder.ApplyConfiguration(new PlaybackStreamVersionConfiguration());
        modelBuilder.ApplyConfiguration(new PlaybackOutboxConfiguration());
        modelBuilder.ApplyConfiguration(new GuildBotStatusConfiguration());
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
