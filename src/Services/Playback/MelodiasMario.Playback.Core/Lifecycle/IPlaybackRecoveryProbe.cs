namespace MelodiasMario.Playback.Core.Lifecycle;

public interface IPlaybackRecoveryProbe
{
    string NodeAddress
    {
        get;
    }
    Task<bool> IsSessionGoneAsync(string nodeAddress, string sessionId, CancellationToken cancellationToken);
    Task<bool> IsPlayerGoneAsync(string nodeSessionId, ulong guildId, CancellationToken cancellationToken);
    Task<bool> IsVoiceConnectedAsync(string nodeSessionId, ulong guildId, string discordVoiceSessionId,
        ulong voiceChannelId, CancellationToken cancellationToken);
}
