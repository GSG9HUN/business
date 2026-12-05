namespace MelodiasMario.Identity.Persistence.Guilds;

internal sealed class GuildDataEntity
{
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
