using MelodiasMario.InternalHttp.Security;
using Microsoft.AspNetCore.Builder;

namespace MelodiasMario.InternalHttp.Hosting;

/// <summary>Maps connectivity probes with the internal authorization policy.</summary>
public static class InternalProbeEndpoints
{
    private const string ProbeRoute = "/internal/v1/probe";
    private const string GuildRoute = ProbeRoute + "/guilds/{guildId}";

    /// <summary>Registers correlation, authentication and both connectivity probes.</summary>
    public static void Map(WebApplication app)
    {
        app.Use(new InternalCorrelationMiddleware(app.Logger).InvokeAsync);
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet(ProbeRoute, InternalProbeHandlers.Probe)
            .RequireAuthorization(InternalAuthentication.Policy);
        app.MapGet(GuildRoute, InternalProbeHandlers.ProbeGuild)
            .RequireAuthorization(InternalAuthentication.Policy);
    }
}
