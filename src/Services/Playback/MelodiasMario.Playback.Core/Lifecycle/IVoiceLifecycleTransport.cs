using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>Host operations that require the registered player, remote node or owned cleanup.</summary>
public interface IVoiceLifecycleTransport
{
    TimeSpan LeaveDeadline
    {
        get;
    }
    Task<bool> HasPlayerAsync(ulong guildId, CancellationToken cancellationToken);
    Task<bool> IsSessionGoneAsync(string nodeAddress, string nodeSessionId, CancellationToken cancellationToken);
    Task<LeaveResult> CleanupAsync(ulong guildId, PlayerHandle? player);
    void ObserveCleanup(Task<LeaveResult> cleanup, ulong guildId);
}
