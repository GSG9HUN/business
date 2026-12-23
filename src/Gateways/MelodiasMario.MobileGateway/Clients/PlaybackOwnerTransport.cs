using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>Signs only private Playback requests. Never retries an ambiguous mutation.</summary>
public sealed class PlaybackOwnerTransport(IHttpClientFactory factory, InternalClientSettings settings)
{
    /// <summary>
    /// Sends a request to the Playback service and returns the deserialized response data.
    /// </summary>
    /// <param name="route">The route for the request.</param>
    /// <param name="guildId">The guild ID.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <param name="body">The request body.</param>
    /// <param name="userId">The user ID.</param>
    /// <typeparam name="T">The type of the response data.</typeparam>
    /// <returns>The deserialized response data.</returns>
    /// <exception cref="PlaybackUnavailableException"></exception>
    public async Task<T> ReadAsync<T>(string route, ulong guildId, CancellationToken ct, object? body = null, ulong? userId = null)
    {
        var response = await SendAsync<GuildView<T>>(route, body, userId.HasValue ? new InternalActor(userId.Value, guildId) : null, ct);
        if (response.GuildId != guildId || response.Data is null)
        {
            throw new PlaybackUnavailableException(new InvalidDataException("Mismatched guild view."));
        }

        return response.Data;
    }

    /// <summary>
    /// Sends a request to the Playback service and returns the deserialized response data.
    /// </summary>
    /// <param name="request">The request object.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <typeparam name="T">The type of the response data.</typeparam>
    /// <returns>The deserialized response data.</returns>
    public Task<T> PresenceAsync<T>(PresenceSelection request, CancellationToken ct) =>
        SendAsync<T>("read/presence", request, null, ct);

    private async Task<T> SendAsync<T>(string route, object? body, InternalActor? actor, CancellationToken ct)
    {
        using var client = factory.CreateClient("PlaybackCommands");
        var method = body is RepeatRequest ? HttpMethod.Put : body is null ? HttpMethod.Get : HttpMethod.Post;

        using var message = new HttpRequestMessage(method, "/internal/v1/playback/views/" + route);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(actor));

        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        try
        {
            if (body is not RepeatRequest)
            {
                var operation = route.StartsWith("read/", StringComparison.Ordinal)
                    ? route.Split('/', 3)[1]
                    : route.Split('/', 2)[0];
                Realtime.RealtimeMetrics.RecordOwnerRead(operation);
            }

            using var response = await client.SendAsync(message, ct);

            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new HttpRequestException("Playback request rejected.", null, response.StatusCode);
            }

            return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new HttpRequestException("Missing Playback response.");
        }
        catch (Exception error) when (!ct.IsCancellationRequested && error is JsonException or OperationCanceledException or HttpRequestException)
        {
            throw new PlaybackUnavailableException(error);
        }
    }
}

/// <summary>
/// Represents an exception that occurs when a playback response is unavailable or invalid.
/// </summary>
/// <param name="cause">The underlying exception that caused the playback unavailability.</param>
public sealed class PlaybackUnavailableException(Exception cause)
    : HttpRequestException("Playback response unavailable.", cause, (cause as HttpRequestException)?.StatusCode);
