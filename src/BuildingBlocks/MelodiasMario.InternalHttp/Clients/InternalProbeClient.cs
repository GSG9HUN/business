using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.InternalHttp.Clients;

/// <summary>
/// Sends read-only migration probes. Business calls belong to the owning feature's typed client.
/// </summary>
public abstract class InternalProbeClient
{
    private readonly HttpClient _httpClient;
    private readonly InternalClientSettings _internalClientSettings;

    protected InternalProbeClient(HttpClient httpClient, InternalClientSettings internalClientSettings)
    {
        _httpClient = httpClient;
        _internalClientSettings = internalClientSettings;
    }

    public Task<InternalCallStatus> ProbeAsync(CancellationToken cancellationToken = default)
    {
        return ProbeCoreAsync("/internal/v1/probe", null, cancellationToken);
    }

    public Task<InternalCallStatus> ProbeGuildAsync(
        InternalActor actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var guildId = actor.GuildId.ToString(CultureInfo.InvariantCulture);
        var path = $"/internal/v1/probe/guilds/{guildId}";

        return ProbeCoreAsync(path, actor, cancellationToken);
    }

    private async Task<InternalCallStatus> ProbeCoreAsync(
        string path,
        InternalActor? actor,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var address = new Uri(_internalClientSettings.BaseAddress, path);
        var token = InternalTokenIssuer.Create(_internalClientSettings.Caller, _internalClientSettings.Audience, _internalClientSettings.Key, actor);
        var correlationId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");

        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Correlation-Id", correlationId);

        try
        {
            // Do not retry an uncertain call. A probe succeeds only with HTTP 204.
            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            return MapStatusCode(response.StatusCode);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return InternalCallStatus.Timeout;
        }
        catch (HttpRequestException)
        {
            return InternalCallStatus.Unavailable;
        }
    }

    private static InternalCallStatus MapStatusCode(HttpStatusCode statusCode)
    {
        return statusCode switch
        {
            HttpStatusCode.NoContent => InternalCallStatus.Success,
            HttpStatusCode.Unauthorized => InternalCallStatus.Unauthorized,
            HttpStatusCode.Forbidden => InternalCallStatus.Forbidden,
            HttpStatusCode.NotFound => InternalCallStatus.NotFound,
            HttpStatusCode.Conflict => InternalCallStatus.Conflict,
            HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout => InternalCallStatus.Timeout,
            HttpStatusCode.TooManyRequests or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable
                => InternalCallStatus.Unavailable,
            _ => InternalCallStatus.UnexpectedResponse
        };
    }
}
