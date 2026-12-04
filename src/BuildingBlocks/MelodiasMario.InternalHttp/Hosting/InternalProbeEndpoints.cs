using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.InternalHttp.Hosting;

/// <summary>Non-business connectivity probes. A matching guild claim is not a resource access check.</summary>
public static class InternalProbeEndpoints
{
    public static void Map(WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            if (!context.Request.Path.StartsWithSegments("/internal/v1"))
            {
                await next(context);
                return;
            }

            var supplied = context.Request.Headers["X-Correlation-Id"];
            var id = supplied.Count == 1 && Guid.TryParseExact(supplied[0], "N", out var parsed)
                ? parsed.ToString("N") : Guid.NewGuid().ToString("N");
            context.Response.Headers["X-Correlation-Id"] = id;
            using var scope = app.Logger.BeginScope("InternalCorrelationId={CorrelationId}", id);
            await next(context);
            app.Logger.LogInformation("Internal request completed with status {StatusCode}", context.Response.StatusCode);
        });
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/internal/v1/probe", () => Results.NoContent())
            .RequireAuthorization(InternalAuthentication.Policy);
        app.MapGet("/internal/v1/probe/guilds/{guildId}", ProbeGuild)
            .RequireAuthorization(InternalAuthentication.Policy);
    }

    private static IResult ProbeGuild(ulong guildId, ClaimsPrincipal caller)
        => InternalAuthentication.HasDelegatedGuild(caller, guildId)
            ? Results.NoContent() : Results.StatusCode(StatusCodes.Status403Forbidden);
}
