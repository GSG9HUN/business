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

    private sealed record Preference(long Revision, DateTimeOffset Expires, TwentyFourSevenSettingsRecord Settings);

    private readonly ConcurrentDictionary<ulong, Preference> _preferences = new();

    public void Forget(ulong guildId)
    {
        _preferences.TryRemove(guildId, out _);
        _retryAfter.TryRemove(guildId, out _);
    }

    private async Task<TwentyFourSevenSettingsRecord> ReadSettingsAsync(ulong guildId, CancellationToken token)
    {
        var revision = gate.Revision(guildId);
        if (_preferences.TryGetValue(guildId, out var cached) &&
            cached.Revision == revision && clock.GetUtcNow() < cached.Expires)
        {
            return cached.Settings;
        }

        var settings = await persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(guildId, token);
        _preferences[guildId] = new(revision, clock.GetUtcNow().AddMinutes(1), settings);
        return settings;
    }

    public async Task ExecuteAsync(ulong guildId, Func<CancellationToken, Task<(long? Current, bool RepeatList)>> readCheckpoint,
        Func<VoiceRecoveryDestination?, CancellationToken, Task> reconcile, CancellationToken cancellationToken, Func<bool>? hasReadyAttempt = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var mutex = gate.Get(guildId);
        if (!await mutex.WaitAsync(0, cancellationToken))
        {
            return;
        }

        try
        {
            if (_preferences.TryGetValue(guildId, out var previous) && previous.Revision != gate.Revision(guildId))
            {
                Forget(guildId);
            }

            if (_retryAfter.TryGetValue(guildId, out var retry) && retry > clock.GetUtcNow())
            {
                return;
            }

            var settings = await ReadSettingsAsync(guildId, cancellationToken);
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
