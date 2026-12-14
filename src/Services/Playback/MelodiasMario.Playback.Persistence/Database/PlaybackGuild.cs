using MelodiasMario.Playback.Persistence.Lifecycle;
using MelodiasMario.Playback.Persistence.Queue;
using MelodiasMario.Playback.Persistence.Queue.Entities;
using MelodiasMario.Playback.Persistence.Status;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>
/// Represents the persisted guild data row mapped by the EF Core model.
/// </summary>
public class PlaybackGuild : IQueueGuild, IPersistentVoiceGuild
{

    /// <summary>
    /// The Discord guild identifier.
    /// </summary>
    public ulong GuildId
    {
        get; set;
    }

    /// <summary>
    /// Whether premium access is enabled for the guild.
    /// </summary>
    public bool IsPremium
    {
        get; set;
    }

    /// <summary>
    /// The premium expiration time in UTC, or null when no expiration is recorded.
    /// </summary>
    public DateTimeOffset? PremiumUntilUtc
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
    /// Whether the bot should maintain a voice connection even without playback or other users.
    /// </summary>
    public bool IsTwentyFourSevenEnabled
    {
        get; set;
    }

    /// <summary>
    /// The voice channel to reconnect to while twenty-four-seven mode is enabled.
    /// </summary>
    public ulong? PreferredVoiceChannelId
    {
        get; set;
    }

    /// <summary>
    /// The text channel used for playback notifications associated with the persistent voice connection.
    /// </summary>
    public ulong? PreferredTextChannelId
    {
        get; set;
    }

    /// <summary>
    /// The guild's persisted playback state.
    /// </summary>
    public GuildPlaybackStateEntity? PlaybackState
    {
        get; set;
    }

    /// <summary>
    /// The guild's persisted voice connection status.
    /// </summary>
    public GuildBotStatusEntity? BotStatus
    {
        get; set;
    }

    /// <summary>
    /// The queue entries associated with the guild.
    /// </summary>
    public ICollection<GuildQueueItemEntity> QueueItems { get; set; } = new List<GuildQueueItemEntity>();
}
