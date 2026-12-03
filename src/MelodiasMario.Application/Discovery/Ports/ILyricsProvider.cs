using MelodiasMario.Application.Discovery.Models;

namespace MelodiasMario.Application.Discovery.Ports;

/// <summary>Loads raw lyrics fields through the host's existing provider transport and error contract.</summary>
public interface ILyricsProvider
{
    /// <summary>Loads lyrics for the supplied playable source identity without changing playback.</summary>
    Task<LyricsDocument?> GetAsync(string trackIdentifier, CancellationToken cancellationToken);
}
