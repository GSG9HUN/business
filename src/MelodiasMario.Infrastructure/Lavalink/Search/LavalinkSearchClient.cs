using System.Net;
using System.Text.Json;
using MelodiasMario.Application.Search.Constants;
using Microsoft.Extensions.Options;

namespace API.Services.MusicSearch;

/// <summary>
/// Sends authenticated, size-limited Lavalink search requests with a caller-linked timeout.
/// </summary>
/// <param name="httpClient">The HTTP client managed by the dependency-injection HTTP client factory.</param>
/// <param name="options">The injected typed configuration for this component.</param>
public sealed class LavalinkSearchClient(HttpClient httpClient, IOptions<MusicSearchOptions> options)
{
    private const int MaxResponseBytes = 2 * 1024 * 1024;
    private const int MaximumJsonDepth = 32;
    private const int DefaultRetrySeconds = 30;
    private const int MinimumRetrySeconds = 1;
    private const int MaximumRetrySeconds = 3600;
    private const int UnavailableStatusCode = 503;
    private const int RateLimitedStatusCode = 429;
    private const int TimeoutStatusCode = 504;
    private const string AuthorizationHeader = "Authorization";

    /// <summary>
    /// Requests a bounded Lavalink JSON response and maps upstream failures while preserving caller cancellation.
    /// </summary>
    /// <param name="relativePath">The relative path value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The parsed response, owned by the caller, or null for an empty upstream response.</returns>
    public async Task<JsonDocument?> GetAsync(string relativePath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.Password))
        {
            throw new MusicSearchException(
                MusicSearchConstants.SearchNotConfigured,
                "Music search is not configured.",
                UnavailableStatusCode
            );
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));
        using var request = new HttpRequestMessage(HttpMethod.Get, relativePath);
        request.Headers.Add(AuthorizationHeader, options.Value.Password);
        try
        {
            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);

            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                return null;
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var retry = response.Headers.RetryAfter;
                var seconds = retry?.Delta?.TotalSeconds ?? (retry?.Date - DateTimeOffset.UtcNow)?.TotalSeconds ?? DefaultRetrySeconds;
                throw new MusicSearchException(
                    MusicSearchConstants.ProviderRateLimited,
                    "The provider is rate limited.",
                    RateLimitedStatusCode,
                    (int)Math.Clamp(Math.Ceiling(seconds), MinimumRetrySeconds, MaximumRetrySeconds)
                );
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Forbidden)
            {
                throw new MusicSearchException(
                    MusicSearchConstants.ProviderUnavailable,
                    "The search service cannot authenticate upstream.",
                    UnavailableStatusCode
                );
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new MusicSearchException(MusicSearchConstants.ProviderFailure, "The search provider request failed.");
            }

            await response.Content.LoadIntoBufferAsync(MaxResponseBytes, timeout.Token);
            return JsonDocument.Parse(
                await response.Content.ReadAsByteArrayAsync(timeout.Token),
                new JsonDocumentOptions { MaxDepth = MaximumJsonDepth }
            );
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MusicSearchException(MusicSearchConstants.ProviderTimeout, "The search provider timed out.", TimeoutStatusCode);
        }
        catch (HttpRequestException)
        {
            throw new MusicSearchException(
                MusicSearchConstants.ProviderUnavailable,
                "The search provider is unavailable.",
                UnavailableStatusCode
            );
        }
        catch (JsonException)
        {
            throw new MusicSearchException(MusicSearchConstants.InvalidProviderResponse, "The search provider returned invalid data.");
        }
    }
}
