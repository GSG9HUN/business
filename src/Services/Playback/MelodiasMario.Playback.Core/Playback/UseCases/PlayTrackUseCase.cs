using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Appends an authorized request and starts the waiting queue if the player is idle.</summary>
public sealed class PlayTrackUseCase(PlaybackRequestHandler playbackRequestHandler)
{
    public Task<PlaybackRequestOutcome> ExecuteAsync(PlaybackRequest request, IPlaybackRequestContext context, CancellationToken cancellationToken) =>
        playbackRequestHandler.PlayAsync(request, context, priority: false, cancellationToken);
}
