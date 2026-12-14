namespace MelodiasMario.Playback.Persistence.Status;

public interface IGuildBotStatusRow
{
    ulong GuildId
    {
        get; set;
    }
    string? ConnectedVoiceChannelName
    {
        get; set;
    }
    int ConnectedVoiceUserCount
    {
        get; set;
    }
    DateTimeOffset UpdatedAtUtc
    {
        get; set;
    }
}
