namespace MelodiasMario.Identity.Persistence.Users;

internal sealed class MobileAppUserEntity
{
    public ulong DiscordUserId
    {
        get;
        set;
    }

    public string Username
    {
        get;
        set;
    } = string.Empty;

    public string? GlobalName
    {
        get;
        set;
    }

    public string? AvatarHash
    {
        get;
        set;
    }

    public DateTimeOffset CreatedAtUtc
    {
        get;
        set;
    }

    public DateTimeOffset LastLoginAtUtc
    {
        get;
        set;
    }
}
