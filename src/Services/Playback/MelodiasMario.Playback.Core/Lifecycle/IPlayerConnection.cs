using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>Runtime operations for a single voice connection. Cleanup outlives the caller's deadline.</summary>
public interface IPlayerConnection
{
    Task PrepareAsync(CancellationToken cancellationToken);
    Task<PlayerHandle> JoinAsync(ulong guildId, ulong channelId, CancellationToken cancellationToken);
    Task WaitUntilReadyAsync(PlayerHandle handle, CancellationToken cancellationToken);
    Task RestoreAsync(PlayerHandle handle, float? volume, CancellationToken cancellationToken);
    Task<bool> IsRegisteredAsync(PlayerHandle handle, CancellationToken cancellationToken);
    Task<bool> ValidateAsync(PlayerHandle handle, CancellationToken cancellationToken);
    Task<LeaveResult> CleanupAsync(ulong guildId, PlayerHandle? handle, bool joinInvoked);
}
