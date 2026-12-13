using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Persistence;
using MelodiasMario.Identity.Persistence.Language;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

internal static class PlaybackGuildEndpoints
{
    internal static void MapPlaybackGuildEndpoints(this WebApplication app)
    {
        app.MapGet("/internal/v1/identity/playback/entitlements", async Task<IResult> (
            HttpContext context, LegacyProjectionReader reader, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var caller = context.User;
            if (caller.FindFirst("iss")?.Value != "playback"
                || caller.HasClaim(claim => claim.Type is "sub" or "actor_id" or "guild_id"))
            {
                return Results.StatusCode(403);
            }

            return Results.Content(await reader.ReadPremiumAsync(ct), "application/json");
        }).RequireAuthorization(InternalAuthentication.Policy);

        var routes = app.MapGroup("/internal/v1/identity/playback/{guildId}")
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(async (context, next) =>
            {
                var caller = context.HttpContext.User;

                if (caller.FindFirst("iss")?.Value != "playback" || caller.HasClaim(claim => claim.Type == "sub"))
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }

                return await next(context);
            });

        // Only the Discord host observes guild availability. Bootstrapping grants no premium rights.
        routes.MapPost("/available", async Task<IResult> (
            ulong guildId,
            HttpContext httpContext,
            IGuildRepository guildRepository,
            GuildLanguageStore guildLanguageStore,
            CancellationToken cancellationToken) =>
        {
            if (guildId == 0 || httpContext.User.HasClaim(claim => claim.Type is "actor_id" or "guild_id"))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            await guildRepository.EnsureGuildExistsAsync(guildId, cancellationToken);
            var language = await guildLanguageStore.ReadAsync(guildId, cancellationToken);

            return Results.Ok(new IdentityReply<string>(language));
        });

        routes.MapGet("/premium", async Task<IResult> (
            ulong guildId,
            HttpContext httpContext,
            IGuildRepository guildRepository,
            CancellationToken cancellationToken) =>
        {
            httpContext.Response.Headers.CacheControl = "no-store";
            if (!InternalAuthentication.HasDelegatedGuild(httpContext.User, guildId))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            var active = await guildRepository.IsPremiumAsync(guildId, cancellationToken);
            return Results.Ok(new IdentityReply<bool>(active));
        });

        routes.MapPut("/language", async Task<IResult> (
            ulong guildId,
            HttpContext httpContext,
            GuildLanguageChange change,
            GuildLanguageStore guildLanguageStore,
            CancellationToken cancellationToken) =>
        {
            // Playback authorizes the live Discord command. Mobile OAuth membership is independent.
            if (!InternalAuthentication.HasDelegatedGuild(httpContext.User, guildId))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            if (!LanguageCode.TryNormalize(change.Language, out var normalized))
            {
                return Results.BadRequest();
            }

            await guildLanguageStore.SaveAsync(guildId, normalized, cancellationToken);

            return Results.Ok(new IdentityReply<string>(normalized));
        });
    }
}
