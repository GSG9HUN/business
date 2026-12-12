namespace MelodiasMario.Playback.Core.Lifecycle;

public interface IPlaybackRecoveryProbe
{
    Task<bool> IsVoiceConnectedAsync(string nodeSessionId, ulong guildId, string discordVoiceSessionId,
        ulong voiceChannelId, CancellationToken cancellationToken);
}
