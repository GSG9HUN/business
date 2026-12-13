using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Discovery.Contracts;
using MelodiasMario.Discovery.Contracts.Favorites;
using MelodiasMario.Discovery.Contracts.Lyrics;
using MelodiasMario.Discovery.Contracts.Recommendations;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.DiscoveryIntegration;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Every operation uses one signed request. Failed writes never fall back to a second store.</summary>
public sealed class TrackDiscoveryClient(IHttpClientFactory httpClientFactory, InternalClientSettings settings) : IDiscoveryClient
{
    private const string Favorites = "me/favorites";

    public async Task<DiscoveredTracks> LoadTracksAsync(ulong userId, string query, string mode, CancellationToken cancellationToken)
    {
        var result = await SendAsync<PlaybackLoadResponse>(userId, HttpMethod.Post, "playback/tracks",
            new PlaybackLoadRequest(query, mode), cancellationToken);
        if (result.Tracks is null || result.Tracks.Any(string.IsNullOrWhiteSpace))
        {
            throw new DiscoveryUnavailableException("InvalidProviderResponse", 502);
        }

        return new(result.IsPlaylist, result.Tracks);
    }

    public async Task<string?> GetLyricsAsync(ulong userId, string encoded, CancellationToken cancellationToken) =>
        (await SendAsync<LyricsResponse>(userId, HttpMethod.Post, "lyrics", new LyricsRequest(encoded), cancellationToken)).Text;

    public async Task<IReadOnlyList<string>> RecommendAsync(ulong? userId, string source, string identifier, CancellationToken cancellationToken) =>
        (await SendAsync<RadioResponse>(userId, HttpMethod.Post, "recommendations", new RadioRequest(source, identifier), cancellationToken)).Tracks;

    public async Task<SavedFavorite> SaveAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken)
    {
        var result = await SendAsync<FavoriteResponse>(userId, HttpMethod.Post, Favorites, Source(seed), cancellationToken);
        return Single(result) ?? throw new DiscoveryUnavailableException("InvalidProviderResponse", 502);
    }

    public async Task<SavedFavorite?> FindAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken) =>
        Single(await SendAsync<FavoriteResponse>(userId, HttpMethod.Post, Favorites + "/current", Source(seed), cancellationToken));

    public async Task<SavedFavorite?> GetAsync(ulong userId, long id, CancellationToken cancellationToken) =>
        Single(await SendAsync<FavoriteResponse>(userId, HttpMethod.Get, $"{Favorites}/{id}", null, cancellationToken));

    public async Task<FavoritePage> ListAsync(ulong userId, int page, bool clamp, CancellationToken cancellationToken)
    {
        var result = await SendAsync<FavoriteResponse>(userId, HttpMethod.Get, $"{Favorites}?page={page}&clamp={clamp}", null, cancellationToken);
        return new FavoritePage(result.Items.Select(Map).ToArray(), result.Total, result.Page);
    }

    public async Task<bool> RemoveAsync(ulong userId, long id, CancellationToken cancellationToken) =>
        (await SendAsync<FavoriteResponse>(userId, HttpMethod.Delete, $"{Favorites}/{id}", null, cancellationToken)).Removed;

    private static FavoriteSourceRequest Source(TrackSeed seed) => new(seed.Source, seed.Identifier, seed.Encoded, seed.Title, seed.Author);

    private static SavedFavorite Map(FavoriteItem item) => new(item.Id, item.TrackIdentifier, item.Title, item.Author);

    private static SavedFavorite? Single(FavoriteResponse result) =>
        result.Items.SingleOrDefault() is { } item ? Map(item) : null;

    private async Task<T> SendAsync<T>(ulong? userId, HttpMethod method, string path, object? body, CancellationToken ct) where T : class
    {
        using var client = httpClientFactory.CreateClient("discovery-content");
        using var request = new HttpRequestMessage(method, new Uri(settings.BaseAddress, "/internal/v1/" + path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(subject: userId));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        try
        {
            using var response = await client.SendAsync(request, ct);
            if ((int)response.StatusCode is 429 or 502 or 503 or 504)
            {
                var error = await response.Content.ReadFromJsonAsync<DiscoveryError>(ct);
                throw new DiscoveryUnavailableException(error?.Code ?? "ProviderUnavailable", (int)response.StatusCode);
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DiscoveryUnavailableException("ProviderTimeout", 504);
        }
        catch (HttpRequestException)
        {
            throw new DiscoveryUnavailableException("ProviderUnavailable", 503);
        }
        catch (JsonException)
        {
            throw new DiscoveryUnavailableException("InvalidProviderResponse", 502);
        }
    }
}
