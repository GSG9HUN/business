using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>Validates an existing binding without joining or sending a Discord response.</summary>
public interface IPlaybackSessionValidator
{
    Task<bool> ValidateExistingAsync(PlaybackSession session, CancellationToken cancellationToken);
}
