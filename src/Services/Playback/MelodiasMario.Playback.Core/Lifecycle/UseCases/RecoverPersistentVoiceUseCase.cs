using System.Collections.Concurrent;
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
    TimeProvider clock)
{
    private readonly ConcurrentDictionary<ulong, DateTimeOffset> _retryAfter = new();

    public async Task ExecuteAsync(ulong guildId, Func<CancellationToken, Task<(long? Current, bool RepeatList)>> readCheckpoint,
        Func<VoiceRecoveryDestination?, CancellationToken, Task> reconcile, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var mutex = gate.Get(guildId);
        if (!await mutex.WaitAsync(0, cancellationToken))
        {
            return;
        }

        try
        {
            if (_retryAfter.TryGetValue(guildId, out var retry) && retry > clock.GetUtcNow())
            {
                return;
            }

            var settings = await persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
            VoiceRecoveryDestination? target = null;
            if (settings.IsEnabled)
            {
                if (settings.VoiceChannelId is > 0 && settings.TextChannelId is > 0)
                {
                    target = new(settings.VoiceChannelId.Value, settings.TextChannelId.Value, true);
                }
            }
            else if (sessions.GetRecoveryChannels(guildId) is { } channels)
            {
                var (current, repeatList) = await readCheckpoint(cancellationToken);
                var item = current.HasValue ? await queueRepository.GetByIdAsync(current.Value, cancellationToken) : null;
                if ((item?.GuildId == guildId && item.State == QueueItemState.Playing)
                    || await queueRepository.AnyQueuedItemsAsync(guildId, cancellationToken)
                    || (repeatList && (await queueRepository.GetActiveBatchItemsAsync(guildId, cancellationToken)).Count > 0))
                {
                    target = new(channels.VoiceChannelId, channels.TextChannelId, false);
                }
            }

            await reconcile(target, cancellationToken);
            _retryAfter.TryRemove(guildId, out _);
        }
        catch (PlaybackSessionExpiredException)
        {
            // A newer generation owns playback.
        }
        catch (PlaybackOperationBusyException)
        {
            _retryAfter[guildId] = clock.GetUtcNow().AddSeconds(5);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            _retryAfter[guildId] = clock.GetUtcNow().AddSeconds(30);
            throw;
        }
        finally
        {
            mutex.Release();
        }
    }
}
