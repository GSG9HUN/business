using MelodiasMario.Playback.Core.Playback.Internal;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Seeks to an absolute time. Mobile callers must supply the attempt captured at gesture start.</summary>
public sealed class SeekPlaybackUseCase(PlaybackPositionController positionController)
{
    public Task<PlaybackControlOutcome> ExecuteAsync(
        PlaybackControlTarget target,
        string position,
        Guid? expectedPlaybackOperationId = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (expectedPlaybackOperationId == Guid.Empty
            || !PlaybackTimeParser.TryParse(position, secondsOnly: false, out var amount))
        {
            return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.InvalidPosition));
        }

        return positionController.ChangeAsync(target, PlaybackPositionOperation.Seek, amount,
            expectedPlaybackOperationId, cancellationToken);
    }
}
