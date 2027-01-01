using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Core.Playlists.Models;

namespace MelodiasMario.MobileGateway.Core.Playlists;

/// <summary>Captures once and submits only successful queue snapshots to the playlist owner.</summary>
public sealed class SaveQueuePlaylist(IQueueCapture queueCapture, IPlaylistCatalog playlistCatalog)
{
    /// <summary>Preserves the user's occurrence order, actor and operation key across both requests.</summary>
    public async Task<QueuePlaylistResult> ExecuteAsync(
        ulong guildId,
        ulong userId,
        string requestId,
        string name,
        IReadOnlyList<string>? queueItemIds,
        IReadOnlyList<string>? trackUrls,
        CancellationToken cancellationToken
    )
    {
        var capture = await queueCapture.CaptureAsync(guildId, userId, requestId, name, queueItemIds, trackUrls, cancellationToken);

        if (capture.ErrorCode is not null)
        {
            return new QueuePlaylistResult(
                null,
                capture.ErrorCode,
                capture.TrackNumber,
                TrackCount: AppConstants.EmptyTrackCount,
                Duration: AppConstants.EmptyDurationSeconds,
                ArtworkUri: null
            );
        }

        var saved = await playlistCatalog.SaveSnapshotAsync(guildId, requestId, name, capture.Occurrences, cancellationToken);

        return new QueuePlaylistResult(
            saved.PlaylistId,
            saved.ErrorCode,
            capture.TrackNumber,
            capture.Occurrences.Count,
            capture.Duration,
            capture.ArtworkUri
        );
    }
}
