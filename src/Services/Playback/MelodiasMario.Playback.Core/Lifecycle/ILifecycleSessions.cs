using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>Lifecycle transitions run on the same guild store as playback control and track starts.</summary>
public interface ILifecycleSessions
{
    PlaybackSession? CaptureCurrent(ulong guildId);
    bool IsCurrent(PlaybackSession session);
    void RememberRecoveryChannels(PlaybackSession session, ulong voiceChannelId, ulong textChannelId);
    void ForgetRecoveryChannels(ulong guildId);
    (ulong VoiceChannelId, ulong TextChannelId)? GetRecoveryChannels(ulong guildId);
    Task<LeaveResult> LeaveWithDefaultAudioAsync(ulong guildId, Func<PlayerHandle?, Task<LeaveResult>> cleanup);
    Task<LeaveResult> LeaveIfCurrentAsync(PlaybackSession session, Func<PlayerHandle?, Task<LeaveResult>> cleanup);
    Task<bool> RecoverWithoutPlayerAsync(ulong guildId, Func<Task<bool>> recovery);
}
