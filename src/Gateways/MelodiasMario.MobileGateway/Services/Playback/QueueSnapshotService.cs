using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace MelodiasMario.MobileGateway.Services.Playback;

public sealed class QueueSnapshotService(
    PlaybackOwnerClient playback,
    RequesterDisplayNameResolver requesterNames)
{
    public async Task<QueueResponse> ReadAsync(ulong guildId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var waiting = await playback.GetQueuedItemsAsync(guildId, cancellationToken);
        var display = await playback.GetDisplayItemsAsync(guildId, cancellationToken);
        var names = await requesterNames.ResolveQueueAsync(
            waiting.Where(item => item.GuildId == guildId).ToArray(),
            display.Where(item => item.GuildId == guildId).ToArray(), cancellationToken);
        var mapper = await playback.DecodeAsync(guildId, waiting.Concat(display).Select(row => row.TrackIdentifier), cancellationToken);
        return new QueueResponseMapper(mapper).MapWithHistory(guildId, names.Waiting, names.Display);
    }
}
