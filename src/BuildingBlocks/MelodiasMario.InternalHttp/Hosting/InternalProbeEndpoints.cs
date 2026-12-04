using System.Security.Claims;
using MelodiasMario.InternalHttp.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.InternalHttp.Hosting;

/// <summary>
/// Maps non-business connectivity probes. A matching guild claim is not a resource access check.
/// </summary>
public static class InternalProbeEndpoints
{
    private const string CorrelationHeader = "X-Correlation-Id";

    public static void Map(WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            if (!context.Request.Path.StartsWithSegments("/internal/v1"))
            {
                await next(context);
                return;
            }

            var correlationId = GetCorrelationId(context);
            context.Response.Headers[CorrelationHeader] = correlationId;

            using var scope = app.Logger.BeginScope("InternalCorrelationId={CorrelationId}", correlationId);

            await next(context);

            app.Logger.LogInformation(
                "Internal request completed with status {StatusCode}",
                context.Response.StatusCode);
        });

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/internal/v1/probe", () => Results.NoContent())
            .RequireAuthorization(InternalAuthentication.Policy);

        app.MapGet("/internal/v1/probe/guilds/{guildId}", ProbeGuild)
            .RequireAuthorization(InternalAuthentication.Policy);
    }

    private static string GetCorrelationId(HttpContext context)
    {
        var supplied = context.Request.Headers[CorrelationHeader];

        if (supplied.Count == 1 && Guid.TryParseExact(supplied[0], "N", out var parsed))
        {
            return parsed.ToString("N");
        }

        return Guid.NewGuid().ToString("N");
    }

    private static IResult ProbeGuild(ulong guildId, ClaimsPrincipal caller)
    {
        if (!InternalAuthentication.HasDelegatedGuild(caller, guildId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return Results.NoContent();
    }
}
