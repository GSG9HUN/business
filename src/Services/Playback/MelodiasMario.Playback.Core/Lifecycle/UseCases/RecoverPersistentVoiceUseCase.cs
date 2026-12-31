using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Lifecycle.UseCases;

/// <summary>Decides recovery under the same per-guild gate as preference changes and leave.</summary>
public sealed class RecoverPersistentVoiceUseCase(
    PersistentVoiceGate gate,
    IPersistentVoiceRepository persistentVoiceRepository,
    ILifecycleSessions sessions,
    IQueueRepository queueRepository,
    VoiceRecoveryCache voiceRecoveryCache
)
{
    /// <summary>Reconciles a single guild while serializing repairs with explicit voice changes.</summary>
    public async Task ExecuteAsync(
        ulong guildId,
        Func<CancellationToken, Task<(long? Current, bool RepeatList)>> readCheckpoint,
        Func<VoiceRecoveryDestination?, CancellationToken, Task> reconcile,
        Func<bool>? hasReadyAttempt,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var mutex = gate.Get(guildId);

        if (!await mutex.WaitAsync(0, cancellationToken))
        {
            return;
        }

        try
        {
            var revision = gate.Revision(guildId);

            if (!voiceRecoveryCache.CanRetry(guildId, revision))
            {
                return;
            }

            if (!voiceRecoveryCache.TryGetPreferences(guildId, revision, out var settings))
            {
                settings = await persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
                voiceRecoveryCache.SetPreferences(guildId, revision, settings);
            }

            VoiceRecoveryDestination? target = null;

            if (settings.IsEnabled)
            {
                if (settings.VoiceChannelId is > 0 && settings.TextChannelId is > 0)
                {
                    target = new(settings.VoiceChannelId.Value, settings.TextChannelId.Value, true);
                }
            }
            else if (sessions.GetRecoveryChannels(guildId) is { } channels &&
                (hasReadyAttempt?.Invoke() == true || await HasMusicAsync(guildId, readCheckpoint, cancellationToken)))
            {
                target = new(channels.VoiceChannelId, channels.TextChannelId, false);
            }

            await reconcile(target, cancellationToken);
            voiceRecoveryCache.ClearRetry(guildId);
        }
        catch (PlaybackSessionExpiredException)
        {
            // A newer generation owns playback.
        }
        catch (PlaybackOperationBusyException)
        {
            voiceRecoveryCache.ScheduleRetry(guildId, TimeSpan.FromSeconds(5));
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            voiceRecoveryCache.ScheduleRetry(guildId, TimeSpan.FromSeconds(30));
            throw;
        }
        finally
        {
            mutex.Release();
        }
    }

    private async Task<bool> HasMusicAsync(ulong guildId,
        Func<CancellationToken, Task<(long? Current, bool RepeatList)>> readCheckpoint, CancellationToken token)
    {
        var (current, repeatList) = await readCheckpoint(token);
        var item = current.HasValue ? await queueRepository.GetByIdAsync(current.Value, token) : null;

        return (item?.GuildId == guildId && item.State == QueueItemState.Playing)
            || await queueRepository.AnyQueuedItemsAsync(guildId, token)
            || (repeatList && (await queueRepository.GetActiveBatchItemsAsync(guildId, token)).Count > 0);
    }
}
