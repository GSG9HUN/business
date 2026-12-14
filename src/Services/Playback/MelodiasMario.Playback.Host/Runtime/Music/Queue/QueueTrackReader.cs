using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Queue;

/// <summary>Reads the existing serializer and current-track service. Only the Core queue view requests repair.</summary>
public sealed class QueueTrackReader(
    ITrackSerializer serializer,
    ICurrentTrackService currentTrack,
    ILogger<QueueTrackReader> logger) : IQueueTrackReader<ILavaLinkTrack>
{
    public Task<ILavaLinkTrack?> GetCurrentAsync(ulong guildId, CancellationToken cancellationToken) =>
        currentTrack.GetCurrentTrackAsync(guildId, cancellationToken);

    public ILavaLinkTrack? Decode(QueueItemRecord item) => TryDecode(item, null);

    public string? ReadLabel(QueueItemRecord item)
    {
        var track = TryDecode(item, item.Id);
        return track is null ? null : $"{track.Author} - {track.Title}";
    }

    private ILavaLinkTrack? TryDecode(QueueItemRecord item, long? queueItemId)
    {
        try
        {
            return serializer.Deserialize(item.TrackIdentifier, queueItemId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Cannot decode queue occurrence {QueueItemId} for guild {GuildId}.",
                item.Id, item.GuildId);
            return null;
        }
    }
}
