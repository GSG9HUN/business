namespace MelodiasMario.Playback.Persistence.Lifecycle;

/// <summary>Playback-owned columns in the shared guild row during migration.</summary>
public interface IPersistentVoiceGuild
{
    ulong GuildId
    {
        get;
    }
    bool IsTwentyFourSevenEnabled
    {
        get; set;
    }
    ulong? PreferredVoiceChannelId
    {
        get; set;
    }
    ulong? PreferredTextChannelId
    {
        get; set;
    }
    DateTimeOffset UpdatedAtUtc
    {
        get; set;
    }
}
