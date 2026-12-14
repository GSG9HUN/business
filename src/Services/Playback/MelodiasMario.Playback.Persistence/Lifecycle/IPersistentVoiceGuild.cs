namespace MelodiasMario.Playback.Persistence.Lifecycle;

/// <summary>Voice preferences stored in the Playback guild row.</summary>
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
