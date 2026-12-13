using System.Text.Json;
using MelodiasMario.Discovery.Core.Lyrics;
using MelodiasMario.Discovery.Core.Recommendations;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;

namespace MelodiasMario.Discovery.Infrastructure.Tracks;

/// <summary>Stateless REST lookups sharing the bounded, authenticated reader with music search.</summary>
public sealed class LavalinkDiscoveryProvider(LavalinkSearchClient lavalinkSearchClient) : ILyricsProvider, IRecommendationProvider, IPlaybackTrackProvider
{
    public async Task<PlaybackTracks> LoadAsync(string identifier, CancellationToken cancellationToken)
    {
        using var document = await lavalinkSearchClient.GetAsync("v4/loadtracks?identifier=" + Uri.EscapeDataString(identifier), cancellationToken);
        if (document is null)
        {
            return new(false, []);
        }

        var root = document.RootElement;
        var data = Property(root, "data");
        var type = Text(root, "loadType");
        if (type == "empty")
        {
            return new(false, []);
        }

        if (type == "track")
        {
            return new(false, [ReadEncoded(data)]);
        }

        var entries = type == "playlist" ? Property(data, "tracks") : data;
        if (type is not ("playlist" or "search") || entries.ValueKind != JsonValueKind.Array)
        {
            throw new MusicSearchException("ProviderFailure", "Track lookup failed.");
        }

        // Preserve duplicate occurrences and source order. Only the picker is limited to five.
        var tracks = entries.EnumerateArray().Take(type == "playlist" ? int.MaxValue : 5).Select(ReadEncoded).ToArray();
        return new(type == "playlist", tracks);
    }

    private static string ReadEncoded(JsonElement entry)
    {
        var encoded = Text(entry, "encoded");
        return !string.IsNullOrWhiteSpace(encoded) ? encoded
            : throw new MusicSearchException("InvalidProviderResponse", "Track has no encoded identity.");
    }

    public async Task<string?> GetTextAsync(string encoded, CancellationToken cancellationToken)
    {
        using var document = await lavalinkSearchClient.GetAsync("v4/lyrics?track=" + Uri.EscapeDataString(encoded), cancellationToken);
        if (document is null)
        {
            return null;
        }

        var root = document.RootElement;
        var text = Text(root, "text");
        if (!string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        var lines = Property(root, "lines");
        return lines.ValueKind == JsonValueKind.Array
            ? string.Join("\n", lines.EnumerateArray().Select(line => Text(line, "line")).OfType<string>())
            : null;
    }

    public async Task<IReadOnlyList<string>> LoadRadioAsync(string radio, CancellationToken cancellationToken)
    {
        using var document = await lavalinkSearchClient.GetAsync("v4/loadtracks?identifier=" + Uri.EscapeDataString(radio), cancellationToken);
        if (document is null)
        {
            return [];
        }

        var root = document.RootElement;
        if (Text(root, "loadType") == "error")
        {
            throw new MusicSearchException("ProviderFailure", "Radio lookup failed.");
        }

        var data = Property(root, "data");
        var entries = data.ValueKind == JsonValueKind.Array ? data : Property(data, "tracks");
        if (entries.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return entries.EnumerateArray().Select(entry => Text(entry, "encoded")).OfType<string>()
            .Where(encoded => !string.IsNullOrWhiteSpace(encoded)).Distinct(StringComparer.Ordinal).ToArray();
    }

    private static JsonElement Property(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property) ? property : default;

    private static string? Text(JsonElement value, string name)
    {
        var property = Property(value, name);
        return property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    }
}
