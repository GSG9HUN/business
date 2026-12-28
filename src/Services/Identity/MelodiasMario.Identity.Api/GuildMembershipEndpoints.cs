using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Persistence.Guilds;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

internal static class GuildMembershipEndpoints
{
    internal static void MapGuildMembershipEndpoints(this WebApplication app)
    {
        var routes = app.MapGroup("/internal/v1/identity/playback/memberships")
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(async (context, next) =>
            {
                var caller = context.HttpContext.User;
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                var issuers = caller.FindAll("iss").ToArray();

                if (issuers.Length != 1 || issuers[0].Value != "playback"
                    || caller.HasClaim(c => c.Type is "sub" or "actor_id" or "guild_id"))
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }

                return await next(context);
            });

        routes.MapGet("/", (GuildMembershipStore store, CancellationToken ct) => store.ActiveGuildsAsync(ct));

        routes.MapPost("/{guildId}/begin", async Task<IResult> (
            ulong guildId, GuildMembershipStore store, CancellationToken ct) =>
        {
            return guildId == 0 ? Results.BadRequest() : Results.Ok(await store.BeginAsync(guildId, ct));
        });

        routes.MapPut("/{guildId}/{generation}", async Task<IResult> (
            ulong guildId, long generation, GuildMembershipSnapshot snapshot,
            GuildMembershipStore store, CancellationToken ct) =>
        {
            if (guildId == 0 || generation <= 0 || snapshot.OwnerId == 0
                || string.IsNullOrWhiteSpace(snapshot.Name) || snapshot.Name.Length > 100
                || snapshot.IconHash?.Length > 100 || snapshot.PermissionsByUser is not { Count: > 0 }
                || snapshot.PermissionsByUser.ContainsKey(0) || !snapshot.PermissionsByUser.ContainsKey(snapshot.OwnerId))
            {
                return Results.BadRequest();
            }

            var applied = await store.ReplaceAsync(guildId, generation, snapshot.Name, snapshot.IconHash, snapshot.OwnerId, snapshot.PermissionsByUser, ct);
            return applied ? Results.NoContent() : Results.Conflict();
        });

        routes.MapDelete("/{guildId}/{generation}", async Task<IResult> (ulong guildId, long generation, GuildMembershipStore store, CancellationToken ct) =>
        {
            if (guildId == 0 || generation <= 0)
            {
                return Results.BadRequest();
            }

            return await store.RemoveAsync(guildId, generation, ct) ? Results.NoContent() : Results.Conflict();
        });
    }
}
