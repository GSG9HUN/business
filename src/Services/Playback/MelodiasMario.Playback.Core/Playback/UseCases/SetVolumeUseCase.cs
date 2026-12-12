using MelodiasMario.Playback.Core.Playback.Internal;
using System.Globalization;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Only invariant integer percentages in the inclusive range 0–200 are writable.</summary>
public sealed class SetVolumeUseCase(SessionBoundPlaybackExecutor playbackExecutor)
{
    public Task<PlaybackControlOutcome> ExecuteAsync(
        PlaybackControlTarget target,
        string value,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var percent)
            || percent is < 0 or > 200)
        {
            return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.InvalidVolume));
        }

        return playbackExecutor.SetVolumeAsync(target, percent, cancellationToken);
    }
}
