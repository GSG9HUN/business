using MelodiasMario.Playback.Core.Playback.Internal;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Seeks to zero without starting a new playback attempt.</summary>
public sealed class RestartPlaybackUseCase(PlaybackPositionController positionController)
{
    public Task<PlaybackControlOutcome> ExecuteAsync(
        PlaybackControlTarget target,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return positionController.ChangeAsync(target, PlaybackPositionOperation.Restart, TimeSpan.Zero,
            null, cancellationToken);
    }
}
