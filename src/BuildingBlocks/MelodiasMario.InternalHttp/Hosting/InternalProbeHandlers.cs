using System.Security.Claims;
using MelodiasMario.InternalHttp.Security;
using Microsoft.AspNetCore.Http;

namespace MelodiasMario.InternalHttp.Hosting;

/// <summary>Responds to authenticated service connectivity probes.</summary>
internal static class InternalProbeHandlers
{
    /// <summary>Returns success for an authenticated service probe.</summary>
    internal static IResult Probe() => Results.NoContent();

    /// <summary>Requires delegation for the probed guild.</summary>
    internal static IResult ProbeGuild(ulong guildId, ClaimsPrincipal caller)
    {
        if (!InternalAuthentication.HasDelegatedGuild(caller, guildId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return Results.NoContent();
    }
}
