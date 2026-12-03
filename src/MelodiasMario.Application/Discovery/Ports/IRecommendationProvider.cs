using MelodiasMario.Application.Discovery.Models;

namespace MelodiasMario.Application.Discovery.Ports;

/// <summary>Loads ordered recommendation candidates through the host's existing source-radio policy.</summary>
public interface IRecommendationProvider
{
    /// <summary>Loads candidates while retaining the configured adapter's source fallback and provider failure semantics.</summary>
    Task<IEnumerable<DiscoveryTrack>?> LoadAsync(DiscoveryTrack seed, CancellationToken cancellationToken);
}
