namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>Maps the playback_stream_versions columns used by this service.</summary>
internal sealed class PlaybackStreamVersionEntity
{
    /// <summary>Guild identifier stored in playback_stream_versions.</summary>
    public decimal GuildId { get; set; }

    /// <summary>Stream stored in playback_stream_versions.</summary>
    public string Stream { get; set; } = null!;

    /// <summary>Version stored in playback_stream_versions.</summary>
    public long Version { get; set; }
}
