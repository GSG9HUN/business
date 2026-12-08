namespace MelodiasMario.Playlists.Persistence.Database;

internal sealed class SnapshotReceipt
{
    public ulong GuildId
    {
        get;
        set;
    }

    public ulong UserId
    {
        get;
        set;
    }

    public required string RequestId
    {
        get;
        set;
    }

    public required string Fingerprint
    {
        get;
        set;
    }

    public long PlaylistId
    {
        get;
        set;
    }
}
