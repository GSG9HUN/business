using MelodiasMario.Identity.Persistence.Authentication;
using MelodiasMario.Identity.Persistence.Guilds;
using MelodiasMario.Identity.Persistence.Language;
using MelodiasMario.Identity.Persistence.Profile;
using MelodiasMario.Identity.Persistence.Users;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Database;

/// <summary>
/// Maps only Identity-owned storage. Playback and realtime subscription state are excluded.
/// </summary>
public sealed class IdentityDbContext : DbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> dbContextOptions)
        : base(dbContextOptions)
    {
    }

    internal DbSet<GuildDataEntity> GuildData
    {
        get
        {
            return Set<GuildDataEntity>();
        }
    }

    internal DbSet<GuildPremiumAuditEntity> GuildPremiumAudits
    {
        get
        {
            return Set<GuildPremiumAuditEntity>();
        }
    }

    internal DbSet<MobileAppUserEntity> MobileAppUsers
    {
        get
        {
            return Set<MobileAppUserEntity>();
        }
    }

    internal DbSet<UserGuildEntity> UserGuilds
    {
        get
        {
            return Set<UserGuildEntity>();
        }
    }

    internal DbSet<MobileAppSessionEntity> MobileAppSessions
    {
        get
        {
            return Set<MobileAppSessionEntity>();
        }
    }

    internal DbSet<MobileAppUserSettingsEntity> MobileAppUserSettings
    {
        get
        {
            return Set<MobileAppUserSettingsEntity>();
        }
    }

    internal DbSet<GuildLanguagePreferenceEntity> GuildLanguagePreferences
    {
        get
        {
            return Set<GuildLanguagePreferenceEntity>();
        }
    }

    internal DbSet<GuildListRevisionEntity> GuildListRevisions => Set<GuildListRevisionEntity>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigurePostgreSql();
        modelBuilder.ApplyConfiguration(new SchemaMigrationConfiguration());
        modelBuilder.ApplyConfiguration(new GuildDataConfiguration());
        modelBuilder.ApplyConfiguration(new GuildListRevisionConfiguration());
        modelBuilder.ApplyConfiguration(new GuildPremiumAuditConfiguration());
        modelBuilder.ApplyConfiguration(new MobileAppUserConfiguration());
        modelBuilder.ApplyConfiguration(new UserGuildConfiguration());
        modelBuilder.ApplyConfiguration(new MobileAppSessionConfiguration());
        modelBuilder.ApplyConfiguration(new MobileAppUserSettingsConfiguration());
        modelBuilder.ApplyConfiguration(new GuildLanguagePreferenceConfiguration());
    }
}
