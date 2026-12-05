namespace MelodiasMario.Identity.Persistence.Guilds;

internal sealed class UserGuildEntity
{
    public ulong DiscordUserId
    {
        get;
        set;
    }

    public ulong GuildId
    {
        get;
        set;
    }

    public string Name
    {
        get;
        set;
    } = string.Empty;

    public string? IconHash
    {
        get;
        set;
    }

    public ulong Permissions
    {
        get;
        set;
    }

    public bool IsOwner
    {
        get;
        set;
    }

    public DateTimeOffset LastSeenAtUtc
    {
        get;
        set;
    }
}
