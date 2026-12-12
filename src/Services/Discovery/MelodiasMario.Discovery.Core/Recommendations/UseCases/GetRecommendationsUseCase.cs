namespace MelodiasMario.Discovery.Core.Recommendations.UseCases;

/// <summary>Builds only supported radio identifiers. Queue and recent history exclusions belong to Playback.</summary>
public sealed class GetRecommendationsUseCase(IRecommendationProvider recommendationProvider)
{
    public async Task<IReadOnlyList<string>> ExecuteAsync(string? source, string? identifier, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return [];
        }

        var escaped = Uri.EscapeDataString(identifier);
        var radio = source?.ToLowerInvariant() switch
        {
            "spotify" => "sprec:mix:track:" + identifier,
            "youtube" => $"https://www.youtube.com/watch?v={escaped}&list=RD{escaped}",
            _ => null
        };

        return radio is null ? [] : await recommendationProvider.LoadRadioAsync(radio, cancellationToken);
    }
}
