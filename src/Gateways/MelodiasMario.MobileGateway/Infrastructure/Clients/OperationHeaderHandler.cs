using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>Forwards the current mobile write's origin only to internal mutation endpoints.</summary>
internal sealed class OperationHeaderHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get
            && OperationHeader.Read(accessor.HttpContext) is { } operationId)
        {
            request.Headers.Add(OperationHeader.Name, operationId);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
