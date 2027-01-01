using System.Text.Json;
using MelodiasMario.Discovery.Core.Lyrics;
using MelodiasMario.Discovery.Core.Recommendations;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;

namespace MelodiasMario.Discovery.Infrastructure.Tracks;

/// <summary>Stateless REST lookups sharing the bounded, authenticated reader with music search.</summary>
public sealed class LavalinkDiscoveryProvider(LavalinkSearchClient lavalinkSearchClient) : ILyricsProvider, IRecommendationProvider, IPlaybackTrackProvider
{
    private const string SpotifySource = "spotify";
    private const string SpotifyMixPrefix = "sprec:mix:track:";
    private const string YouTubeSource = "youtube";
    private const string YouTubeWatchPrefix = "https://www.youtube.com/watch?v=";
    private const string YouTubeRadioPrefix = "&list=RD";
    private const int MaximumSearchTracks = 5;
    private const string LoadTracksPath = "v4/loadtracks?identifier=";
    private const string DataField = "data";
    private const string LoadTypeField = "loadType";
    private const string EmptyResult = "empty";
    private const string TrackResult = "track";
    private const string PlaylistResult = "playlist";
    private const string TracksField = "tracks";
    private const string SearchResultType = "search";
    private const string ProviderFailureCode = "ProviderFailure";
    private const string EncodedField = "encoded";
    private const string InvalidResponseCode = "InvalidProviderResponse";
    private const string LyricsPath = "v4/lyrics?track=";
    private const string TextField = "text";
    private const string LinesField = "lines";
    private const string LineField = "line";
    private const string TimestampField = "timestamp";
    private const string ErrorResult = "error";

    public async Task<PlaybackTracks> LoadAsync(string identifier, CancellationToken cancellationToken)
    {
        using var document = await lavalinkSearchClient.GetAsync(LoadTracksPath + Uri.EscapeDataString(identifier), cancellationToken);
        if (document is null)
        {
            return new(false, []);
        }

        var root = document.RootElement;
        var data = Property(root, DataField);
        var type = Text(root, LoadTypeField);
        if (type == EmptyResult)
        {
            return new(false, []);
        }

        if (type == TrackResult)
        {
            return new(false, [ReadEncoded(data)]);
        }

        var entries = type == PlaylistResult ? Property(data, TracksField) : data;
        if (type is not (PlaylistResult or SearchResultType)
            || entries.ValueKind != JsonValueKind.Array)
        {
            throw new MusicSearchException(ProviderFailureCode, "Track lookup failed.");
        }

        // Preserve duplicate occurrences and source order. Only the picker is limited to five.
        var tracks = entries.EnumerateArray()
            .Take(type == PlaylistResult ? int.MaxValue : MaximumSearchTracks)
            .Select(ReadEncoded)
            .ToArray();
        return new(type == PlaylistResult, tracks);
    }

    private static string ReadEncoded(JsonElement entry)
    {
        var encoded = Text(entry, EncodedField);
        return !string.IsNullOrWhiteSpace(encoded) ? encoded
            : throw new MusicSearchException(InvalidResponseCode, "Track has no encoded identity.");
    }

    /// <inheritdoc />
    public async Task<TrackLyrics?> GetLyricsAsync(string encoded, CancellationToken cancellationToken)
    {
        var path = LyricsPath + Uri.EscapeDataString(encoded);
        using var document = await lavalinkSearchClient.GetAsync(path, cancellationToken);

        return document is null ? null : ReadLyrics(document.RootElement);
    }

    /// <summary>Retains the full text even if only some of the lines have usable timestamps.</summary>
    private static TrackLyrics? ReadLyrics(JsonElement root)
    {
        var text = Text(root, TextField);
        var lines = Property(root, LinesField);

        if (lines.ValueKind != JsonValueKind.Array)
        {
            return string.IsNullOrWhiteSpace(text) ? null : new TrackLyrics(text, []);
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            var verses = lines.EnumerateArray()
                .Select(entry => Text(entry, LineField))
                .OfType<string>();
            text = string.Join("\n", verses);
        }

        return string.IsNullOrWhiteSpace(text) ? null : new TrackLyrics(text, ReadTimedLines(lines));
    }

    /// <summary>Discards partial timing and combines simultaneous lines into one scroll target.</summary>
    /// <summary>Reads provider timing only when every nonblank verse has a valid timestamp.</summary>
    private static IReadOnlyList<TimedLyricLine> ReadTimedLines(JsonElement lines)
    {
        var timedLines = new List<TimedLyricLine>();

        foreach (var entry in lines.EnumerateArray())
        {
            var verse = Text(entry, LineField);

            if (verse is null)
            {
                return [];
            }

            if (string.IsNullOrWhiteSpace(verse))
            {
                continue;
            }

            var timestamp = Property(entry, TimestampField);

            if (timestamp.ValueKind != JsonValueKind.Number
                || !timestamp.TryGetInt64(out var milliseconds)
                || milliseconds < 0)
            {
                return [];
            }

            timedLines.Add(new TimedLyricLine(milliseconds, verse));
        }

        return timedLines;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> LoadRadioAsync(string source, string identifier, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string radio;

        if (string.Equals(source, SpotifySource, StringComparison.OrdinalIgnoreCase))
        {
            radio = SpotifyMixPrefix + identifier;
        }
        else if (string.Equals(source, YouTubeSource, StringComparison.OrdinalIgnoreCase))
        {
            var escaped = Uri.EscapeDataString(identifier);
            radio = YouTubeWatchPrefix + escaped + YouTubeRadioPrefix + escaped;
        }
        else
        {
            return [];
        }

        using var document = await lavalinkSearchClient.GetAsync(LoadTracksPath + Uri.EscapeDataString(radio), cancellationToken);
        if (document is null)
        {
            return [];
        }

        var root = document.RootElement;
        if (Text(root, LoadTypeField) == ErrorResult)
        {
            throw new MusicSearchException(ProviderFailureCode, "Radio lookup failed.");
        }

        var data = Property(root, DataField);
        var entries = data.ValueKind == JsonValueKind.Array ? data : Property(data, TracksField);
        if (entries.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return entries.EnumerateArray()
            .Select(entry => Text(entry, EncodedField))
            .OfType<string>()
            .Where(encoded => !string.IsNullOrWhiteSpace(encoded))
            .ToArray();
    }

    private static JsonElement Property(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property) ? property : default;

    private static string? Text(JsonElement value, string name)
    {
        var property = Property(value, name);
        return property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    }
}
