namespace MelodiasMario.Playlists.Persistence.Database;

internal sealed class CommandReceipt
{
    public required string CommandId
    {
        get;
        set;
    }

    public ulong GuildId
    {
        get;
        set;
    }

    public required string CommandType
    {
        get;
        set;
    }

    public int SavedCount
    {
        get;
        set;
    }
}
