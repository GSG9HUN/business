namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps the playlist_outbox columns used by this service.</summary>
internal sealed class PlaylistOutboxEntity
{
    /// <summary>Guild identifier stored in playlist_outbox.</summary>
    public ulong GuildId { get; set; }

    /// <summary>Version stored in playlist_outbox.</summary>
    public long Version { get; set; }

    /// <summary>Playlist identifier stored in playlist_outbox.</summary>
    public long PlaylistId { get; set; }

    /// <summary>Event Name stored in playlist_outbox.</summary>
    public string EventName { get; set; } = null!;

    /// <summary>Origin Operation identifier stored in playlist_outbox.</summary>
    public string? OriginOperationId { get; set; }
}
