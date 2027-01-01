namespace MelodiasMario.Discovery.Core.Recommendations;

/// <summary>Returns encoded candidate tracks without accessing player state.</summary>
public interface IRecommendationProvider
{
    /// <summary>Resolves a source and its original track ID. Unsupported sources yield no candidates.</summary>
    Task<IReadOnlyList<string>> LoadRadioAsync(string source, string identifier, CancellationToken cancellationToken);
}
