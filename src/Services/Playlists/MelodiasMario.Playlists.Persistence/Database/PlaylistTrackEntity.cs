namespace MelodiasMario.Playlists.Persistence.Database;

internal sealed class PlaylistTrackEntity
{
    public long Id
    {
        get;
        set;
    }

    public long PlaylistId
    {
        get;
        set;
    }

    public int OrderNumber
    {
        get;
        set;
    }

    public required string Source
    {
        get;
        set;
    }

    public required string TrackIdentifier
    {
        get;
        set;
    }

    public required string TrackUri
    {
        get;
        set;
    }
}
