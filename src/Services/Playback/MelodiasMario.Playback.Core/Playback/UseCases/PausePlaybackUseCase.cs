using MelodiasMario.Playback.Core.Playback.Internal;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Pauses the current track in the caller's voice channel.</summary>
public sealed class PausePlaybackUseCase(SessionBoundPlaybackExecutor playbackExecutor)
{
    public Task<PlaybackControlOutcome> ExecuteAsync(
        PlaybackControlTarget target,
        CancellationToken cancellationToken = default) =>
        playbackExecutor.SetPausedAsync(target, paused: true, cancellationToken);
}
