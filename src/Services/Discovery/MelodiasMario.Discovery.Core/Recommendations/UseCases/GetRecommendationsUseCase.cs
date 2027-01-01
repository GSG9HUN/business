namespace MelodiasMario.Discovery.Core.Recommendations.UseCases;

/// <summary>Returns distinct radio candidates in provider order. Playback owns queue and history exclusions.</summary>
public sealed class GetRecommendationsUseCase(IRecommendationProvider recommendationProvider)
{
    /// <summary>Skips incomplete seeds and preserves the first occurrence of each encoded track.</summary>
    public async Task<IReadOnlyList<string>> ExecuteAsync(string? source, string? identifier, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(identifier))
        {
            return [];
        }

        var candidates = await recommendationProvider.LoadRadioAsync(source, identifier, cancellationToken);
        return candidates.Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}
