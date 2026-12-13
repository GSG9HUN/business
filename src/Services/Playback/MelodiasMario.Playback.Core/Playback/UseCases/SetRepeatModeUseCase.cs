using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Sets the requested mobile mode explicitly. Repeating the request cannot toggle it off.</summary>
public sealed class SetRepeatModeUseCase(IRepeatModeRepository repeatModeRepository)
{
    public Task<RepeatChangeResult> ExecuteAsync(ulong guildId, string? value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RepeatMode? mode = value?.Trim().ToLowerInvariant() switch
        {
            "none" => RepeatMode.None,
            "one" => RepeatMode.One,
            "all" => RepeatMode.All,
            _ => null
        };
        return mode.HasValue
            ? repeatModeRepository.ChangeAsync(guildId, mode.Value, toggle: false, cancellationToken)
            : Task.FromResult(RepeatChangeResult.Invalid);
    }
}
