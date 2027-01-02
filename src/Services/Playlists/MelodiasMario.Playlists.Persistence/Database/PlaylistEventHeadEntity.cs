namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps the playlist_event_heads columns used by this service.</summary>
internal sealed class PlaylistEventHeadEntity
{
    /// <summary>Guild identifier stored in playlist_event_heads.</summary>
    public ulong GuildId { get; set; }

    /// <summary>Version stored in playlist_event_heads.</summary>
    public long Version { get; set; }
}
