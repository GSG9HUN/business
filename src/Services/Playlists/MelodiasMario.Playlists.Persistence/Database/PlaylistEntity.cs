namespace MelodiasMario.Playlists.Persistence.Database;

internal sealed class PlaylistEntity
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

    public required string Name
    {
        get;
        set;
    }

    public string? ArtworkUri
    {
        get;
        set;
    }
}
