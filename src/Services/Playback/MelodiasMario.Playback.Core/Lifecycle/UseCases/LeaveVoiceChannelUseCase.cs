using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Queue;

namespace MelodiasMario.Playback.Core.Lifecycle.UseCases;

/// <summary>Owns leave after admission. The caller can stop waiting without cancelling cleanup.</summary>
public sealed class LeaveVoiceChannelUseCase(
    IPersistentVoiceRepository persistentVoiceRepository,
    IQueueRepository queueRepository,
    ILifecycleSessions sessions,
    IVoiceLifecycleTransport transport,
    PersistentVoiceGate gate)
{
    public async Task<LeaveResult?> ExecuteAsync(ulong guildId, Func<CancellationToken, Task<bool>>? isEligible,
        CancellationToken cancellationToken)
    {
        var mutex = gate.Get(guildId);
        await mutex.WaitAsync(cancellationToken);
        try
        {
            if (isEligible is not null)
            {
                var settings = await persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
                if (settings.IsEnabled || !await isEligible(cancellationToken))
                {
                    return null;
                }
            }

            using (var deadline = new CancellationTokenSource(transport.LeaveDeadline))
            {
                await persistentVoiceRepository.SetTwentyFourSevenSettingsAsync(guildId, false, null, null, deadline.Token);
            }

            sessions.ForgetRecoveryChannels(guildId);
            var result = await sessions.LeaveWithDefaultAudioAsync(guildId, player => transport.CleanupAsync(guildId, player));
            if (result.FullySucceeded)
            {
                using var deadline = new CancellationTokenSource(transport.LeaveDeadline);
                await queueRepository.CloseActiveBatchAsync(guildId, deadline.Token);
            }

            return result;
        }
        finally
        {
            gate.Invalidate(guildId);
            mutex.Release();
        }
    }
}
