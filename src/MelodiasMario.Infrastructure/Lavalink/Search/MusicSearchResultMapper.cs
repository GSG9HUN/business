using System.Net;
using System.Text.Json;
using API.Responses.MusicSearch;
using MelodiasMario.Application.Search.Constants;
using MelodiasMario.Music.Search;

namespace API.Services.MusicSearch;

/// <summary>
/// Validates Lavalink search payloads and maps provider-safe URLs and metadata to music results.
/// </summary>
public static class MusicSearchResultMapper
{
    private const int MillisecondsPerSecond = 1000;
    private const string LoadTypeProperty = "loadType";
    private const string EmptyLoadType = "empty";
    private const string ErrorLoadType = "error";
    private const string SearchLoadType = "search";
    private const string DataProperty = "data";
    private const string PlaylistsProperty = "playlists";
    private const string InfoProperty = "info";
    private const string PluginInfoProperty = "pluginInfo";
    private const string UrlProperty = "url";
    private const string UriProperty = "uri";
    private const string IdentifierProperty = "identifier";
    private const string LengthProperty = "length";
    private const string TotalTracksProperty = "totalTracks";
    private const string IsStreamProperty = "isStream";
    private const string NameProperty = "name";
    private const string TitleProperty = "title";
    private const string AuthorProperty = "author";
    private const string ArtworkUrlProperty = "artworkUrl";
    private const string HttpsScheme = "https";
    private const string LocalHostSuffix = ".local";

    /// <summary>
    /// Validates provider track or playlist results and returns deduplicated, bounded search items.
    /// </summary>
    /// <param name="root">The root value for this operation.</param>
    /// <param name="provider">The injected provider dependency.</param>
    /// <param name="kind">The kind value for this operation.</param>
    /// <param name="canEnqueue">The can enqueue value for this operation.</param>
    /// <param name="maxResults">The max results value for this operation.</param>
    /// <returns>The computed map result.</returns>
    public static MusicSearchResponse Map(
        JsonElement root,
        MusicSearchProvider provider,
        string kind,
        bool canEnqueue,
        int maxResults
    )
    {
        JsonElement entries;

        if (kind == MusicSearchConstants.PlaylistKind)
        {
            entries = Property(root, PlaylistsProperty);
        }
        else
        {
            var loadType = Text(root, LoadTypeProperty);

            if (loadType == EmptyLoadType)
            {
                return new MusicSearchResponse([]);
            }

            if (loadType == ErrorLoadType)
            {
                throw new MusicSearchException(MusicSearchConstants.ProviderFailure, "The search provider could not load results.");
            }

            if (loadType != SearchLoadType)
            {
                throw InvalidResponse();
            }

            entries = Property(root, DataProperty);
        }

        if (entries.ValueKind != JsonValueKind.Array)
        {
            throw InvalidResponse();
        }

        var results = new List<MusicSearchResultResponse>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var entry in entries.EnumerateArray())
        {
            var info = Property(entry, InfoProperty);

            if (info.ValueKind != JsonValueKind.Object)
            {
                throw InvalidResponse();
            }

            var playlist = kind == MusicSearchConstants.PlaylistKind;
            var metadata = playlist ? Property(entry, PluginInfoProperty) : info;
            var url = Text(metadata, UrlProperty) ?? Text(metadata, UriProperty);
            var canonicalUrl = MusicSearchProviders.IsProviderUrl(provider.Id, url) ? url : null;
            var id = Text(metadata, IdentifierProperty) ?? canonicalUrl;

            if (id is null || !seen.Add(id))
            {
                continue;
            }

            var length = Number(info, LengthProperty);
            var count = Number(metadata, TotalTracksProperty);
            var isStream = Property(info, IsStreamProperty).ValueKind == JsonValueKind.True;
            var duration = !playlist
                && !isStream
                && length is >= 0
                && length / MillisecondsPerSecond <= int.MaxValue
                ? (int?)(length / MillisecondsPerSecond)
                : null;
            var enqueue = canEnqueue && canonicalUrl is not null;
            results.Add(new MusicSearchResultResponse(
                Id: id,
                ProviderId: provider.Id,
                Kind: kind,
                Title: Text(info, playlist ? NameProperty : TitleProperty) ?? "Untitled",
                Creator: Text(metadata, AuthorProperty),
                ThumbnailUrl: Artwork(Text(metadata, ArtworkUrlProperty)),
                DurationSeconds: duration,
                ItemCount: playlist && count is >= 0 and <= int.MaxValue ? (int?)count : null,
                CanonicalUrl: canonicalUrl,
                CanEnqueue: enqueue,
                UnavailableReason: enqueue
                    ? null
                    : canonicalUrl is null
                        ? MusicSearchConstants.CanonicalUrlUnavailable
                        : MusicSearchConstants.EnqueueUnavailable
            ));

            if (results.Count >= maxResults)
            {
                break;
            }
        }

        return new MusicSearchResponse(results);
    }

    /// <summary>
    /// Accepts only HTTPS artwork URLs without local hosts, IP literals, credentials, or custom ports.
    /// </summary>
    /// <param name="value">The value value for this operation.</param>
    /// <returns>The converted value, or null when the input is absent or cannot be represented.</returns>
    private static string? Artwork(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme != HttpsScheme
            || !uri.IsDefaultPort
            || !string.IsNullOrEmpty(uri.UserInfo)
            || uri.IsLoopback
            || IPAddress.TryParse(uri.Host, out _)
            || !uri.Host.Contains('.')
            || uri.Host.EndsWith(LocalHostSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return value;
    }

    /// <summary>
    /// Reads a JSON object property or returns an undefined JSON value when it is absent.
    /// </summary>
    /// <param name="element">The element value for this operation.</param>
    /// <param name="name">The name value for this operation.</param>
    /// <returns>The computed property result.</returns>
    internal static JsonElement Property(JsonElement element, string name) => element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(name, out var value) ? value : default;

    /// <summary>
    /// Reads a nonempty JSON string property or returns null.
    /// </summary>
    /// <param name="element">The element value for this operation.</param>
    /// <param name="name">The name value for this operation.</param>
    /// <returns>The converted value, or null when the input is absent or cannot be represented.</returns>
    private static string? Text(JsonElement element, string name)
    {
        var value = Property(element, name);
        return value.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString() : null;
    }

    /// <summary>
    /// Reads an integer JSON property representable as a signed 64-bit value or returns null.
    /// </summary>
    /// <param name="element">The element value for this operation.</param>
    /// <param name="name">The name value for this operation.</param>
    /// <returns>The converted value, or null when the input is absent or cannot be represented.</returns>
    private static long? Number(JsonElement element, string name)
    {
        var value = Property(element, name);
        return value.ValueKind == JsonValueKind.Number
            && value.TryGetInt64(out var number) ? number : null;
    }

    /// <summary>
    /// Creates the safe invalid-provider-response error used for malformed search payloads.
    /// </summary>
    /// <returns>The computed invalid response result.</returns>
    private static MusicSearchException InvalidResponse()
    {
        return new MusicSearchException(MusicSearchConstants.InvalidProviderResponse, "The search provider returned invalid data.");
    }
}
