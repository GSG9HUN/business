using MelodiasMario.Playback.Core.MusicSettings.Models;

namespace MelodiasMario.Playback.Core.MusicSettings;

/// <summary>Retrieves a complete grant snapshot from Identity.</summary>
public interface IPremiumGrantSource
{
    /// <summary>Fails when the owner cannot provide a full snapshot.</summary>
    Task<PremiumGrantSnapshot> ReadAsync(CancellationToken cancellationToken);
}
