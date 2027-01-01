using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients.Constants;
using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Handlers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;

namespace MelodiasMario.MobileGateway.Services.MusicSearch;

/// <summary>Delegates authorized music searches to Discovery.</summary>
internal sealed class RemoteMusicSearchProvider(IHttpContextAccessor httpContextAccessor, IHttpClientFactory httpClientFactory,
    InternalClientSettings settings) : IMusicSearchService
{
    private const string ForbiddenCode = "Forbidden";
    private const string CapabilitiesRoute = "/capabilities";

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

        if (http?.Items[GatewayRequestKeys.GuildId] is not ulong guildId
            || guildId == HttpConstants.InvalidId || !ApiUserContext.TryGetDiscordUserId(http, out var userId))
        {
            throw new MusicSearchException(ForbiddenCode, "Missing authorized guild.", StatusCodes.Status403Forbidden);
        }

        var path = $"/internal/v1/guilds/{guildId}/music-search" + (search is null ? CapabilitiesRoute : "");
        using var request = new HttpRequestMessage(search is null ? HttpMethod.Get : HttpMethod.Post, new Uri(settings.BaseAddress, path));
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken(new InternalActor(userId, guildId))
        );

        if (search is not null)
        {
            request.Content = JsonContent.Create(search);
        }

        try
        {
            using var client = httpClientFactory.CreateClient(GatewayClientNames.DiscoverySearch);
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
            throw new MusicSearchException(
                DiscoveryErrorCodes.ProviderTimeout,
                "The search provider timed out.",
                StatusCodes.Status504GatewayTimeout
            );
        }
        catch (HttpRequestException)
        {
            throw new MusicSearchException(
                DiscoveryErrorCodes.ProviderUnavailable,
                "The search provider is unavailable.",
                StatusCodes.Status503ServiceUnavailable
            );
        }
        catch (JsonException)
        {
            throw new MusicSearchException(DiscoveryErrorCodes.InvalidProviderResponse, "Invalid search service response.");
        }
    }
}
