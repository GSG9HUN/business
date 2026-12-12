using MelodiasMario.Playback.Core.Playback.Internal;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Moves back by whole seconds, bounded by the beginning of the track.</summary>
public sealed class RewindPlaybackUseCase(PlaybackPositionController positionController)
{
    public Task<PlaybackControlOutcome> ExecuteAsync(
        PlaybackControlTarget target,
        string seconds,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!PlaybackTimeParser.TryParse(seconds, secondsOnly: true, out var amount))
        {
            return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.InvalidPosition));
        }

        return positionController.ChangeAsync(target, PlaybackPositionOperation.Rewind, amount,
            null, cancellationToken);
    }
}
