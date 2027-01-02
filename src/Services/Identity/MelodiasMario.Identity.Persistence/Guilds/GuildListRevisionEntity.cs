namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>Maps the guild_list_revisions columns used by this service.</summary>
internal sealed class GuildListRevisionEntity
{
    /// <summary>User identifier stored in guild_list_revisions.</summary>
    public decimal UserId { get; set; }

    /// <summary>Version stored in guild_list_revisions.</summary>
    public long Version { get; set; }

    /// <summary>Membership Version stored in guild_list_revisions.</summary>
    public long MembershipVersion { get; set; }
}
