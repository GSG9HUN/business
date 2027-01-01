using MelodiasMario.Playback.Core.AudioEffects.Internal;

namespace MelodiasMario.Playback.Core.Views;

/// <summary>Projects stored playback settings into a normalized filter definition.</summary>
public static class PlaybackViewExtensions
{
    /// <summary>Uses the default filter definition when the guild has no saved effects.</summary>
    public static async Task<string> ReadFiltersAsync(this IPlaybackView view, ulong guildId, CancellationToken cancellationToken)
    {
        var state = await view.StateAsync(guildId, cancellationToken);
        return state.AudioEffectsJson is null
            ? AudioEffectsStorageCodec.CreateDefaultFilters()
            : AudioEffectsStorageCodec.NormalizeDecibels(state.AudioEffectsJson);
    }
}
