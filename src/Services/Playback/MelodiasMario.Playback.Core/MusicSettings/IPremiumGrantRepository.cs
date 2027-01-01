using MelodiasMario.Playback.Core.MusicSettings.Models;

namespace MelodiasMario.Playback.Core.MusicSettings;

/// <summary>Atomically replaces the local projection, rejecting invalid or stale snapshots.</summary>
public interface IPremiumGrantRepository
{
    /// <summary>Revokes grants missing from the new snapshot in the same write.</summary>
    Task ApplyAsync(PremiumGrantSnapshot snapshot, CancellationToken cancellationToken);
}
