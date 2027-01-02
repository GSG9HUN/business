namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>Maps the playback_outbox columns used by this service.</summary>
internal sealed class PlaybackOutboxEntity
{
    /// <summary>Guild identifier stored in playback_outbox.</summary>
    public decimal GuildId { get; set; }

    /// <summary>Version stored in playback_outbox.</summary>
    public long Version { get; set; }

    /// <summary>Event identifier stored in playback_outbox.</summary>
    public Guid EventId { get; set; }

    /// <summary>Channel stored in playback_outbox.</summary>
    public string Channel { get; set; } = null!;

    /// <summary>Event Name stored in playback_outbox.</summary>
    public string EventName { get; set; } = null!;

    /// <summary>Command Json stored in playback_outbox.</summary>
    public string? CommandJson { get; set; }

    /// <summary>Payload Json stored in playback_outbox.</summary>
    public string? PayloadJson { get; set; }

    /// <summary>Stream Version stored in playback_outbox.</summary>
    public long? StreamVersion { get; set; }

    /// <summary>Origin Operation identifier stored in playback_outbox.</summary>
    public string? OriginOperationId { get; set; }
}
