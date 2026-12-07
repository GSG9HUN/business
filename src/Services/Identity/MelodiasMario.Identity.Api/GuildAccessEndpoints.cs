using System.Security.Claims;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

internal static class GuildAccessEndpoints
{
    internal static void Map(WebApplication app)
    {
        app.MapGet("/internal/v1/guilds/{guildId}/access", CheckAccessAsync)
            .RequireAuthorization(InternalAuthentication.Policy);
    }

    private static async Task<IResult> CheckAccessAsync(
        ulong guildId,
        ClaimsPrincipal caller,
        CheckGuildAccessUseCase checkGuildAccessUseCase,
        CancellationToken cancellationToken)
    {
        if (!InternalAuthentication.HasDelegatedGuild(caller, guildId)
            || !ulong.TryParse(caller.FindFirst(InternalTokenIssuer.ActorClaim)?.Value, out var discordUserId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var access = await checkGuildAccessUseCase.ExecuteAsync(
            discordUserId,
            guildId,
            cancellationToken);

        return access == GuildAccessStatus.Allowed
            ? Results.NoContent()
            : Results.StatusCode(StatusCodes.Status403Forbidden);
    }
}
