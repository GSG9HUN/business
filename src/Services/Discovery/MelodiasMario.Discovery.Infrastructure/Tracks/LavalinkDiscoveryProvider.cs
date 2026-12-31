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

    /// <inheritdoc />
    public async Task<TrackLyrics?> GetLyricsAsync(string encoded, CancellationToken cancellationToken)
    {
        var path = "v4/lyrics?track=" + Uri.EscapeDataString(encoded);
        using var document = await lavalinkSearchClient.GetAsync(path, cancellationToken);

        return document is null ? null : ReadLyrics(document.RootElement);
    }

    /// <summary>Retains the full text even if only some of the lines have usable timestamps.</summary>
    private static TrackLyrics? ReadLyrics(JsonElement root)
    {
        var text = Text(root, "text");
        var lines = Property(root, "lines");

        if (lines.ValueKind != JsonValueKind.Array)
        {
            return string.IsNullOrWhiteSpace(text) ? null : new TrackLyrics(text, []);
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            var verses = lines.EnumerateArray()
                .Select(entry => Text(entry, "line"))
                .OfType<string>();
            text = string.Join("\n", verses);
        }

        return string.IsNullOrWhiteSpace(text) ? null : new TrackLyrics(text, ReadTimedLines(lines));
    }

    /// <summary>Discards partial timing and combines simultaneous lines into one scroll target.</summary>
    private static IReadOnlyList<TimedLyricLine> ReadTimedLines(JsonElement lines)
    {
        var timedLines = new List<TimedLyricLine>();

        foreach (var entry in lines.EnumerateArray())
        {
            var verse = Text(entry, "line");

            if (verse is null)
            {
                return [];
            }

            if (string.IsNullOrWhiteSpace(verse))
            {
                continue;
            }

            var timestamp = Property(entry, "timestamp");

            if (timestamp.ValueKind != JsonValueKind.Number
                || !timestamp.TryGetInt64(out var milliseconds)
                || milliseconds < 0)
            {
                return [];
            }

            timedLines.Add(new TimedLyricLine(milliseconds, verse));
        }

        if (timedLines.Count > 1
            && timedLines.All(line => line.TimestampMillis == 0))
        {
            return [];
        }

        return timedLines.GroupBy(line => line.TimestampMillis)
            .OrderBy(group => group.Key)
            .Select(group => new TimedLyricLine(group.Key, string.Join("\n", group.Select(line => line.Text))))
            .ToArray();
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
