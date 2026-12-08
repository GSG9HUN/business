using API.Mapping;
using DC_bot.Interface.Service.Persistence.Queue;
using MelodiasMario.Playback.Core.PlaylistIntegration;

namespace API.Handlers.Playlists;

internal sealed class LegacyQueueSnapshotReader(IQueueRepository queueRepository) : IQueueSnapshotReader
{
    public async Task<IReadOnlyList<QueueOccurrence>> ReadAsync(
        ulong guildId, IReadOnlyCollection<long> ids, CancellationToken cancellationToken)
    {
        var items = await queueRepository.GetSnapshotItemsAsync(guildId, ids, cancellationToken);

        return items.Select(item =>
        {
            var decoded = TrackResponseMapper.TryMapQueueTrack(item.TrackIdentifier, item.Position);
            return new QueueOccurrence(item.GuildId, item.Id, item.TrackIdentifier, decoded?.TrackUri,
                decoded?.Duration ?? 0, decoded?.ArtworkUri);
        }).ToArray();
    }
}
