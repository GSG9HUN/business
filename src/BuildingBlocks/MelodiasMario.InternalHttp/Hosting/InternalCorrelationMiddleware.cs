using MelodiasMario.InternalHttp.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.InternalHttp.Hosting;

/// <summary>Scopes internal request logs to a correlation ID.</summary>
internal sealed class InternalCorrelationMiddleware(ILogger logger)
{
    private const string CorrelationHeader = "X-Correlation-Id";
    private const string InternalPath = "/internal/v1";
    private const string CorrelationFormat = "N";

    /// <summary>Echoes a valid correlation ID or issues one for the internal request.</summary>
    internal async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (!context.Request.Path.StartsWithSegments(InternalPath))
        {
            await next(context);
            return;
        }

        var correlationId = GetCorrelationId(context);
        context.Response.Headers[CorrelationHeader] = correlationId;

        using var scope = logger.BeginScope("InternalCorrelationId={CorrelationId}", correlationId);

        await next(context);

        logger.LogInformation(
            "Internal request completed with status {StatusCode}",
            context.Response.StatusCode);
    }

    /// <summary>Accepts only an unhyphenated GUID from the supplied header.</summary>
    private static string GetCorrelationId(HttpContext context)
    {
        var supplied = context.Request.Headers[CorrelationHeader];

        if (supplied.Count == AppConstants.SingleValueCount
            && Guid.TryParseExact(supplied[0], CorrelationFormat, out var parsed))
        {
            return parsed.ToString(CorrelationFormat);
        }

        return Guid.NewGuid().ToString(CorrelationFormat);
    }
}
