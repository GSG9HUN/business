namespace MelodiasMario.Discovery.Core.Recommendations;

/// <summary>Returns encoded candidate tracks without accessing player state.</summary>
public interface IRecommendationProvider
{
    Task<IReadOnlyList<string>> LoadRadioAsync(string radio, CancellationToken cancellationToken);
}
