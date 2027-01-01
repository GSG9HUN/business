using MelodiasMario.MobileGateway.Core.Playlists.Models;

namespace MelodiasMario.MobileGateway.Core.Playlists;

/// <summary>Obtains an ordered queue capture for the authorized actor from Playback.</summary>
public interface IQueueCapture
{
    /// <summary>Uses the same request identifier that will identify the playlist write.</summary>
    Task<QueueCaptureResult> CaptureAsync(
        ulong guildId,
        ulong userId,
        string requestId,
        string name,
        IReadOnlyList<string>? queueItemIds,
        IReadOnlyList<string>? trackUrls,
        CancellationToken cancellationToken
    );
}
