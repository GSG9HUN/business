using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.Discovery.Contracts.Favorites;
using MelodiasMario.Discovery.Contracts.Lyrics;
using MelodiasMario.Discovery.Contracts.Recommendations;
using MelodiasMario.Discovery.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.MobileGateway.Clients.Constants;
using MelodiasMario.MobileGateway.Core.Discovery;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>Calls Discovery on behalf of the authenticated mobile user.</summary>
public sealed class TrackDiscoveryClient(IHttpClientFactory httpClientFactory, IConfiguration configuration) : ITrackDiscovery
{
    private const string LyricsRoute = "lyrics";
    private const string RecommendationsRoute = "recommendations";
    private const string CurrentRoute = "/current";
    private const string Favorites = "me/favorites";

    private readonly InternalClientSettings settings = InternalClientSettings.Read(
        configuration,
        InternalServiceNames.MobileGateway,
        InternalServiceNames.Discovery
    );

    /// <summary>Retrieves the full response, including timing when available.</summary>
    public Task<LyricsResponse> GetLyricsAsync(ulong userId, string encoded, CancellationToken cancellationToken) =>
        SendAsync<LyricsResponse>(userId, HttpMethod.Post, LyricsRoute, new LyricsRequest(encoded), cancellationToken);

    public async Task<IReadOnlyList<string>> RecommendAsync(ulong? userId, string source, string identifier, CancellationToken cancellationToken) =>
        (await SendAsync<RadioResponse>(
            userId,
            HttpMethod.Post,
            RecommendationsRoute,
            new RadioRequest(source, identifier),
            cancellationToken
        )).Tracks;

    public async Task<SavedFavorite> SaveAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken)
    {
        var result = await SendAsync<FavoriteResponse>(userId, HttpMethod.Post, Favorites, Source(seed), cancellationToken);
        return Single(result)
            ?? throw new DiscoveryUnavailableException(DiscoveryErrorCodes.InvalidProviderResponse, StatusCodes.Status502BadGateway);
    }

    public async Task<SavedFavorite?> FindAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken) =>
        Single(await SendAsync<FavoriteResponse>(userId, HttpMethod.Post, Favorites + CurrentRoute, Source(seed), cancellationToken));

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
        using var client = httpClientFactory.CreateClient(GatewayClientNames.DiscoveryContent);
        using var request = new HttpRequestMessage(method, new Uri(settings.BaseAddress, OwnerRoutes.Root + path));
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken(subject: userId)
        );
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        try
        {
            using var response = await client.SendAsync(request, ct);
            if ((int)response.StatusCode is StatusCodes.Status429TooManyRequests
                or StatusCodes.Status502BadGateway
                or StatusCodes.Status503ServiceUnavailable
                or StatusCodes.Status504GatewayTimeout)
            {
                var error = await response.Content.ReadFromJsonAsync<DiscoveryError>(ct);
                throw new DiscoveryUnavailableException(error?.Code ?? DiscoveryErrorCodes.ProviderUnavailable, (int)response.StatusCode);
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DiscoveryUnavailableException(DiscoveryErrorCodes.ProviderTimeout, StatusCodes.Status504GatewayTimeout);
        }
        catch (HttpRequestException)
        {
            throw new DiscoveryUnavailableException(DiscoveryErrorCodes.ProviderUnavailable, StatusCodes.Status503ServiceUnavailable);
        }
        catch (JsonException)
        {
            throw new DiscoveryUnavailableException(DiscoveryErrorCodes.InvalidProviderResponse, StatusCodes.Status502BadGateway);
        }
    }
}
