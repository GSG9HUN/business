using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Playback;

namespace MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Queue.Models;

/// <summary>
/// Combines track, source, provider, and requester metadata for durable enqueueing.
/// </summary>
/// <param name="Track">The track whose identity and metadata are used by the operation.</param>
/// <param name="SourceQuery">The source query supplied for this operation.</param>
/// <param name="SourceSearchMode">The source search mode supplied for this operation.</param>
/// <param name="RequestedBy">The requested by supplied for this operation.</param>
/// <param name="RequestedByDisplayName">Plain requester name for non-Discord clients, when captured.</param>
public sealed record QueueTrackToEnqueue(
    ILavaLinkTrack Track,
    string? SourceQuery,
    TrackSearchMode? SourceSearchMode,
    string? RequestedBy,
    string? RequestedByDisplayName = null)
{
    /// <summary>Converts the Lavalink track and search mode to the durable queue input.</summary>
    internal QueueItemToEnqueue ToQueueItem(ITrackSerializer serializer) =>
        new(
            serializer.Serialize(Track),
            SourceQuery,
            TrackSearchModeNames.Serialize(SourceSearchMode),
            RequestedBy,
            RequestedByDisplayName
        );
}
