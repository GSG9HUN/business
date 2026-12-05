namespace MelodiasMario.Identity.Persistence.Guilds;

internal sealed class GuildPremiumAuditEntity
{
    public long Id
    {
        get;
        set;
    }

    public ulong GuildId
    {
        get;
        set;
    }

    public long? ChangedByUserId
    {
        get;
        set;
    }

    public bool OldIsPremium
    {
        get;
        set;
    }

    public bool NewIsPremium
    {
        get;
        set;
    }

    public DateTimeOffset ChangedAtUtc
    {
        get;
        set;
    }

    public string? Note
    {
        get;
        set;
    }
}
