using DC_bot.Entities.MobileApps;
using DC_bot.Entities.Playlists;

namespace DC_bot.Entities.Guilds;

/// <summary>Extra navigations used only by the shared database during rollback.</summary>
public class GuildDataEntity : PlaybackGuild
{
    /// <summary>
    /// The audit entries recording changes to the guild's premium status.
    /// </summary>
    public ICollection<GuildPremiumAuditEntity> PremiumAuditEntries { get; set; } = new List<GuildPremiumAuditEntity>();

    /// <summary>
    /// The saved playlists associated with the guild.
    /// </summary>
    public ICollection<PlaylistEntity> Playlists { get; set; } = new List<PlaylistEntity>();

    /// <summary>
    /// The persisted user memberships associated with the guild.
    /// </summary>
    public ICollection<UserGuildEntity> UserGuilds { get; set; } = new List<UserGuildEntity>();
}
