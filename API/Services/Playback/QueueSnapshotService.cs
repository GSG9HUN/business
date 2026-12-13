using API.Mapping;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;
using MelodiasMario.Playback.Core.Queue;

namespace API.Services.Playback;

/// <summary>Shared, non-repairing HTTP and realtime snapshot for an already authorized guild.</summary>
public sealed class QueueSnapshotService(
    IQueueRepository queueRepository,
    RequesterDisplayNameResolver requesterNames)
{
    public async Task<QueueResponse> ReadAsync(ulong guildId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var waiting = await queueRepository.GetQueuedItemsAsync(guildId, cancellationToken);
        var display = await queueRepository.GetDisplayItemsAsync(guildId, cancellationToken);
        var names = await requesterNames.ResolveQueueAsync(
            waiting.Where(item => item.GuildId == guildId).ToArray(),
            display.Where(item => item.GuildId == guildId).ToArray(), cancellationToken);
        return QueueResponseMapper.MapWithHistory(guildId, names.Waiting, names.Display);
    }
}
