using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.InternalHttp.Clients;

/// <summary>Only the read-only migration probes. Add typed business calls in their owning feature.</summary>
public abstract class InternalProbeClient(HttpClient http, InternalClientSettings settings)
{
    public Task<InternalCallStatus> ProbeAsync(CancellationToken cancellationToken = default)
        => ProbeCoreAsync("/internal/v1/probe", null, cancellationToken);

    public Task<InternalCallStatus> ProbeGuildAsync(InternalActor actor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return ProbeCoreAsync("/internal/v1/probe/guilds/" + actor.GuildId.ToString(CultureInfo.InvariantCulture),
            actor, cancellationToken);
    }

    private async Task<InternalCallStatus> ProbeCoreAsync(string path, InternalActor? actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(settings.BaseAddress, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",
            InternalTokenIssuer.Create(settings.Caller, settings.Audience, settings.Key, actor));
        request.Headers.Add("X-Correlation-Id", Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N"));

        try
        {
            // No automatic retries, redirects or response-body parsing. A probe must return exactly 204.
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            return response.StatusCode switch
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
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return InternalCallStatus.Timeout;
        }
        catch (HttpRequestException)
        {
            return InternalCallStatus.Unavailable;
        }
    }
}
