using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Toggles track repeat without displacing the other repeat mode.</summary>
public sealed class ToggleTrackRepeatUseCase(IRepeatModeRepository repeatModeRepository)
{
    public Task<RepeatChangeResult> ExecuteAsync(ulong guildId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return repeatModeRepository.ChangeAsync(guildId, RepeatMode.One, toggle: true, cancellationToken);
    }
}
