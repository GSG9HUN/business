namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>Stores the guild entitlement and the generation that fences membership changes.</summary>
internal sealed class GuildDataEntity
{
    /// <summary>Indicates whether the bot is installed in this guild.</summary>
    public bool BotPresent { get; set; } = true;

    /// <summary>Monotonic version used to reject superseded membership snapshots.</summary>
    public long MembershipGeneration { get; set; }

    public ulong GuildId
    {
        get;
        set;
    }

    public bool IsPremium
    {
        get;
        set;
    }

    public DateTimeOffset? PremiumUntilUtc
    {
        get;
        set;
    }

    public DateTimeOffset UpdatedAtUtc
    {
        get;
        set;
    }
}
