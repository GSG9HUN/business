using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.AudioEffects;

/// <summary>Remote reads do not stage or confirm a filter change.</summary>
public interface IAudioEffectsTransport
{
    Task<bool> ValidateAsync(PlayerHandle player, CancellationToken cancellationToken);
    Task<IReadOnlySet<string>> GetSupportedFiltersAsync(PlayerHandle player, CancellationToken cancellationToken);
    Task<AudioEffectsObservation> ReadAsync(PlayerHandle player, CancellationToken cancellationToken);
    void Stage(PlayerHandle player, PlaybackFilterState state);
    Task CommitAsync(PlayerHandle player, CancellationToken cancellationToken);
}
