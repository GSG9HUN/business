using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Lifecycle.Internal;

/// <summary>Determines when a disconnect is proven and which pending attempts may be settled.</summary>
public sealed class PlaybackCleanupService(
    IPlaybackRecoveryProbe probe,
    IQueueRepository queueRepository,
    IPersistentVoiceRepository persistentVoiceRepository,
    ILifecycleSessions sessions)
{
    public async Task<bool> IsGoneAsync(ulong guildId, string? nodeSessionId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(nodeSessionId) && await probe.IsPlayerGoneAsync(nodeSessionId, guildId, cancellationToken))
        {
            return true;
        }

        var pending = await queueRepository.GetPendingStartsAsync(guildId, cancellationToken);
        foreach (var item in pending)
        {
            if (item.GuildId != guildId || !await GoneAsync(item, cancellationToken))
            {
                return false;
            }
        }

        return pending.Count > 0;
    }

    public async Task<bool> SettleAndShouldClearAsync(ulong guildId, LeavePhaseState remote, string? disconnectedSessionId,
        Func<CancellationToken, Task<long?>> readCurrentId, CancellationToken cancellationToken)
    {
        if (remote is not (LeavePhaseState.Succeeded or LeavePhaseState.NotApplicable))
        {
            throw new InvalidOperationException("Remote disconnect is unconfirmed.");
        }

        foreach (var item in await queueRepository.GetPendingStartsAsync(guildId, cancellationToken))
        {
            var confirmed = item.TransportConfirmed && !string.IsNullOrWhiteSpace(disconnectedSessionId)
                && item.NodeAddress == probe.NodeAddress && item.NodeSessionId == disconnectedSessionId;
            if (item.GuildId != guildId || item.OperationId == Guid.Empty || remote != LeavePhaseState.Succeeded
                || (!confirmed && !await GoneAsync(item, cancellationToken)))
            {
                throw new InvalidOperationException("Uncertain remote transport is not fenced.");
            }

            if (!await queueRepository.ResolveDisconnectedStartAsync(guildId, item.QueueItemId, item.OperationId, cancellationToken))
            {
                throw new InvalidOperationException("Pending ownership changed during cleanup.");
            }
        }

        var settings = await persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
        if (settings.IsEnabled)
        {
            return false;
        }

        if (sessions.GetRecoveryChannels(guildId) is not null && await readCurrentId(cancellationToken) is { } id)
        {
            var current = await queueRepository.GetByIdAsync(id, cancellationToken);
            return current?.GuildId != guildId || current.State != QueueItemState.Playing;
        }

        return true;
    }

    private async Task<bool> GoneAsync(PendingPlaybackStart item, CancellationToken cancellationToken) =>
        !string.IsNullOrWhiteSpace(item.NodeAddress) && !string.IsNullOrWhiteSpace(item.NodeSessionId)
        && await probe.IsSessionGoneAsync(item.NodeAddress, item.NodeSessionId, cancellationToken);
}
