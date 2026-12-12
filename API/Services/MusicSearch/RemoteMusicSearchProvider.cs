using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using API.Handlers;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;

namespace API.Services.MusicSearch;

/// <summary>The public handler completes membership and premium checks before delegation.</summary>
internal sealed class RemoteMusicSearchProvider(IHttpContextAccessor httpContextAccessor, IHttpClientFactory httpClientFactory,
    InternalClientSettings settings) : IMusicSearchService
{
    public async Task<IReadOnlyList<MusicSearchCapabilityResponse>> GetCapabilitiesAsync(CancellationToken cancellationToken)
    {
        return await SendAsync<MusicSearchCapabilityResponse[]>(null, cancellationToken);
    }

    public Task<MusicSearchResponse> SearchAsync(string? provider, string? kind, string? query, string? pageToken,
        CancellationToken cancellationToken)
    {
        return SendAsync<MusicSearchResponse>(new SearchRequest(provider, kind, query, pageToken), cancellationToken);
    }

    private async Task<T> SendAsync<T>(SearchRequest? search, CancellationToken ct) where T : class
    {
        var http = httpContextAccessor.HttpContext;

        if (http?.Items["guildId"] is not ulong guildId || guildId == 0 || !ApiUserContext.TryGetDiscordUserId(http, out var userId))
        {
            throw new MusicSearchException("Forbidden", "Missing authorized guild.", 403);
        }

        var path = $"/internal/v1/guilds/{guildId}/music-search" + (search is null ? "/capabilities" : "");
        using var request = new HttpRequestMessage(search is null ? HttpMethod.Get : HttpMethod.Post, new Uri(settings.BaseAddress, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(new InternalActor(userId, guildId)));

        if (search is not null)
        {
            request.Content = JsonContent.Create(search);
        }

        try
        {
            using var client = httpClientFactory.CreateClient("discovery-search");
            using var response = await client.SendAsync(request, ct);

            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity or HttpStatusCode.TooManyRequests
                or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout)
            {
                var error = await response.Content.ReadFromJsonAsync<MusicSearchErrorResponse>(ct);

                if (error is { ErrorCode.Length: > 0, ErrorMessage.Length: > 0 })
                {
                    var retry = response.Headers.RetryAfter?.Delta?.TotalSeconds;
                    throw new MusicSearchException(error.ErrorCode, error.ErrorMessage, (int)response.StatusCode, (int?)retry);
                }

                throw new JsonException();
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new MusicSearchException("ProviderTimeout", "The search provider timed out.", 504);
        }
        catch (HttpRequestException)
        {
            throw new MusicSearchException("ProviderUnavailable", "The search provider is unavailable.", 503);
        }
        catch (JsonException)
        {
            throw new MusicSearchException("InvalidProviderResponse", "Invalid search service response.");
        }
    }
}
