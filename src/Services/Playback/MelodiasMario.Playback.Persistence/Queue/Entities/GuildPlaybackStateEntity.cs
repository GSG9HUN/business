using MelodiasMario.Playback.Persistence.Database;
namespace MelodiasMario.Playback.Persistence.Queue.Entities;

/// <summary>
/// Represents the persisted guild playback state row mapped by the EF Core model.
/// </summary>
public class GuildPlaybackStateEntity
{

    /// <summary>Latest eligible vote count; null before a ready player observation.</summary>
    public int? SkipVoteCount
    {
        get; set;
    }

    /// <summary>Half-room threshold for the last live voting observation.</summary>
    public int? SkipVotesRequired
    {
        get; set;
    }

    /// <summary>Timestamp used to expire vote projections after bot interruption.</summary>
    public DateTimeOffset? SkipVotesUpdatedAtUtc
    {
        get; set;
    }


    /// <summary>Last authoritative Lavalink filter map; null until explicitly synchronized.</summary>
    public string? AudioEffectsJson
    {
        get; set;
    }

    /// <summary>The last acknowledged output percentage; null until a player has been observed.</summary>
    public int? VolumePercent
    {
        get; set;
    }

    /// <summary>
    /// The Discord guild identifier.
    /// </summary>
    public ulong GuildId
    {
        get; set;
    }

    /// <summary>
    /// Whether the current track should repeat.
    /// </summary>
    public bool IsRepeating
    {
        get; set;
    }

    /// <summary>
    /// Whether the active playback batch should repeat.
    /// </summary>
    public bool IsRepeatingList
    {
        get; set;
    }

    /// <summary>
    /// Whether playback is paused.
    /// </summary>
    public bool IsPaused
    {
        get; set;
    }

    /// <summary>
    /// The persisted playback position in seconds.
    /// </summary>
    public int PositionSeconds
    {
        get; set;
    }

    /// <summary>
    /// The UTC time at which the playback position was recorded, or null when unavailable.
    /// </summary>
    public DateTimeOffset? PositionUpdatedAtUtc
    {
        get; set;
    }

    /// <summary>
    /// The current track identifier, or null when no track is selected.
    /// </summary>
    public string? CurrentTrackIdentifier
    {
        get; set;
    }

    /// <summary>
    /// The associated queue entry identifier, or null when no entry is associated.
    /// </summary>
    public long? QueueItemId
    {
        get; set;
    }

    /// <summary>
    /// The active playback batch identifier, or null when no batch is active.
    /// </summary>
    public long? ActiveBatchId
    {
        get; set;
    }

    /// <summary>
    /// The UTC time of the most recent persisted update.
    /// </summary>
    public DateTimeOffset UpdatedAtUtc
    {
        get; set;
    }

    /// <summary>
    /// The guild associated with this object.
    /// </summary>
    public PlaybackGuild Guild { get; set; } = null!;
}
