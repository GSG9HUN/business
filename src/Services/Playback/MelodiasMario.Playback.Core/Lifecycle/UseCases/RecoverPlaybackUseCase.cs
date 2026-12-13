using MelodiasMario.Playback.Core.Queue;

namespace MelodiasMario.Playback.Core.Lifecycle.UseCases;

/// <summary>Releases only durable starts whose bound node session is proven gone. No remote replay.</summary>
public sealed class RecoverPlaybackUseCase(ILifecycleSessions sessions, IVoiceLifecycleTransport transport, IQueueRepository queueRepository)
{
    public async Task<bool> ExecuteAsync(ulong guildId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if ((await queueRepository.GetPendingStartsAsync(guildId, cancellationToken)).Count == 0)
        {
            return true;
        }

        return await sessions.RecoverWithoutPlayerAsync(guildId, async () =>
        {
            if (await transport.HasPlayerAsync(guildId, cancellationToken))
            {
                return false;
            }

            var current = await queueRepository.GetPendingStartsAsync(guildId, cancellationToken);
            foreach (var item in current)
            {
                if (item.GuildId != guildId || item.OperationId == Guid.Empty
                    || string.IsNullOrWhiteSpace(item.NodeAddress) || string.IsNullOrWhiteSpace(item.NodeSessionId)
                    || !await transport.IsSessionGoneAsync(item.NodeAddress, item.NodeSessionId, cancellationToken)
                    || !await queueRepository.ResolveDisconnectedStartAsync(guildId, item.QueueItemId, item.OperationId, cancellationToken))
                {
                    return false;
                }
            }

            return true;
        });
    }
}
