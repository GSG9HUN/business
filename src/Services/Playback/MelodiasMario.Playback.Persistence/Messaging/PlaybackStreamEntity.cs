namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>Maps the playback_streams columns used by this service.</summary>
internal sealed class PlaybackStreamEntity
{
    /// <summary>Guild identifier stored in playback_streams.</summary>
    public decimal GuildId { get; set; }

    /// <summary>Version stored in playback_streams.</summary>
    public long Version { get; set; }
}
