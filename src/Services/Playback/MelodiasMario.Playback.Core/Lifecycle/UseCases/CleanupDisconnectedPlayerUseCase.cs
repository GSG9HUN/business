using MelodiasMario.Playback.Core.Lifecycle.Models;

namespace MelodiasMario.Playback.Core.Lifecycle.UseCases;

/// <summary>A join may stop waiting, but the original generation retains its cleanup task.</summary>
public sealed class CleanupDisconnectedPlayerUseCase(ILifecycleSessions sessions, IVoiceLifecycleTransport transport)
{
    public async Task ExecuteAsync(ulong guildId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var captured = sessions.CaptureCurrent(guildId);
        if (captured is null || await transport.HasPlayerAsync(guildId, cancellationToken))
        {
            return;
        }

        Task<LeaveResult> cleanup;
        try
        {
            cleanup = sessions.LeaveIfCurrentAsync(captured, player => transport.CleanupAsync(guildId, player));
        }
        catch (PlaybackSessionExpiredException)
        {
            return;
        }

        transport.ObserveCleanup(cleanup, guildId);
        if (!(await cleanup.WaitAsync(cancellationToken)).FullySucceeded)
        {
            throw new PlaybackOperationBusyException("The disconnected player cleanup has not fully settled.");
        }
    }
}
