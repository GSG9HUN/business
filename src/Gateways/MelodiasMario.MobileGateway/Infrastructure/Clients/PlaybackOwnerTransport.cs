using System.Net.Http.Headers;
using System.Net;
using System.Text.Json;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients.Constants;
using MelodiasMario.MobileGateway.Core.Playlists.Models;
using MelodiasMario.MobileGateway.Core.Playlists;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>Signs only private Playback requests. Never retries an ambiguous mutation.</summary>
public sealed class PlaybackOwnerTransport(IHttpClientFactory factory, InternalClientSettings settings) : IQueueCapture
{
    private const string ReadPrefix = "read/";
    private const string PresenceRoute = "read/presence";
    private const string ViewsRoute = "/internal/v1/playback/views/";
    private const string CaptureRoute = "capture";

    /// <inheritdoc />
    public async Task<QueueCaptureResult> CaptureAsync(
        ulong guildId,
        ulong userId,
        string requestId,
        string name,
        IReadOnlyList<string>? queueItemIds,
        IReadOnlyList<string>? trackUrls,
        CancellationToken cancellationToken
    )
    {
        var request = new QueueCaptureRequest(guildId, requestId, name, queueItemIds?.ToArray(), trackUrls?.ToArray());
        var reply = await ReadAsync<QueueCaptureReply>(CaptureRoute, guildId, cancellationToken, request, userId);
        var occurrences = reply.ErrorCode is null
            ? reply.Items.Select(item => new QueueOccurrence(item.Id, item.Identifier, item.Url))
                .ToArray()
            : Array.Empty<QueueOccurrence>();

        return new QueueCaptureResult(reply.ErrorCode, reply.TrackNumber, reply.Duration, reply.ArtworkUri, occurrences);
    }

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
        SendAsync<T>(PresenceRoute, request, null, ct);

    private async Task<T> SendAsync<T>(string route, object? body, InternalActor? actor, CancellationToken ct)
    {
        using var client = factory.CreateClient(GatewayClientNames.PlaybackCommands);
        var method = body is RepeatRequest ? HttpMethod.Put : body is null ? HttpMethod.Get : HttpMethod.Post;

        using var message = new HttpRequestMessage(method, ViewsRoute + route);
        message.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken(actor)
        );

        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        try
        {
            if (body is not RepeatRequest)
            {
                var path = route.StartsWith(ReadPrefix, StringComparison.Ordinal) ? route[ReadPrefix.Length..] : route;
                var separator = path.IndexOf('/');
                var operation = separator < 0 ? path : path[..separator];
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
