namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>Maps the lavalink_owner columns used by this service.</summary>
internal sealed class LavalinkOwnerEntity
{
    /// <summary>Singleton stored in lavalink_owner.</summary>
    public bool Singleton { get; set; }

    /// <summary>Epoch stored in lavalink_owner.</summary>
    public long Epoch { get; set; }

    /// <summary>Origin stored in lavalink_owner.</summary>
    public string? Origin { get; set; }

    /// <summary>Session identifier stored in lavalink_owner.</summary>
    public string? SessionId { get; set; }
}
