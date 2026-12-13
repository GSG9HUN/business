using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Inserts the resolved batch before the waiting queue without interrupting the playing track.</summary>
public sealed class PlayNextTrackUseCase(PlaybackRequestHandler playbackRequestHandler)
{
    public Task<PlaybackRequestOutcome> ExecuteAsync(PlaybackRequest request, IPlaybackRequestContext context, CancellationToken cancellationToken) =>
        playbackRequestHandler.PlayAsync(request, context, priority: true, cancellationToken);
}
