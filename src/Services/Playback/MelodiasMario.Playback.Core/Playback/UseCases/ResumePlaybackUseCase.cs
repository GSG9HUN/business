using MelodiasMario.Playback.Core.Playback.Internal;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Resumes the current track in the caller's voice channel.</summary>
public sealed class ResumePlaybackUseCase(SessionBoundPlaybackExecutor playbackExecutor)
{
    public Task<PlaybackControlOutcome> ExecuteAsync(
        PlaybackControlTarget target,
        CancellationToken cancellationToken = default) =>
        playbackExecutor.SetPausedAsync(target, paused: false, cancellationToken);
}
