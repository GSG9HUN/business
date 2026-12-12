using MelodiasMario.Playback.Core.Playback.Internal;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Moves forward by whole seconds, bounded by the last playable millisecond.</summary>
public sealed class ForwardPlaybackUseCase(PlaybackPositionController positionController)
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

        return positionController.ChangeAsync(target, PlaybackPositionOperation.Forward, amount,
            null, cancellationToken);
    }
}
