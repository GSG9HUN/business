using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Persistence.Guilds;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

internal static class PlaylistAccessEndpoints
{
    internal static void MapPlaylistAccess(this WebApplication app)
    {
        app.MapGet("/internal/v1/identity/playlists/{guildId}/access", ReadAsync)
            .RequireAuthorization(InternalAuthentication.Policy);
    }

    private static async Task<IResult> ReadAsync(
        ulong guildId, HttpContext context, GuildRepository guildRepository, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        var caller = context.User;

        if (!caller.HasClaim("iss", "playlists") || !InternalAuthentication.HasDelegatedGuild(caller, guildId)
            || !ulong.TryParse(caller.FindFirst("actor_id")?.Value, out var userId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var observed = DateTimeOffset.UtcNow;
        var access = await guildRepository.ReadPlaylistAccessAsync(guildId, userId, cancellationToken);

        if (access is not { } grant)
        {
            return Results.NotFound();
        }

        var premium = grant.Premium && (grant.Until is null || grant.Until > observed);

        return Results.Ok(new PlaylistAccessReply(guildId, userId, premium, grant.Member, observed, grant.Until));
    }
}
