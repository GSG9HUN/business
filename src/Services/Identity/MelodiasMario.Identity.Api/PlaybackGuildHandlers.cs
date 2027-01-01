using System.IdentityModel.Tokens.Jwt;
using System.Net.Mime;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Language.UseCases;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Handles playback guild requests and maps responses to the HTTP contract.</summary>
internal static class PlaybackGuildHandlers
{
    /// <summary>Returns the current grants only to the non-delegated Playback host.</summary>
    internal static async Task<IResult> EntitlementsAsync(
        HttpContext context,
        PlaybackGuildService playbackGuildService,
        CancellationToken cancellationToken
    )
    {
        context.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;
        var caller = context.User;

        if (caller.FindFirst(JwtRegisteredClaimNames.Iss)?.Value != InternalServiceNames.Playback
            || caller.HasClaim(claim => claim.Type is JwtRegisteredClaimNames.Sub
                or InternalTokenIssuer.ActorClaim
                or InternalTokenIssuer.GuildClaim))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var snapshot = await playbackGuildService.GetGrantsAsync(cancellationToken);
        var grants = snapshot.Grants.Select(grant => new { guild = grant.GuildId, expires = grant.Expires });

        return Results.Json(new
        {
            captured = snapshot.Captured,
            grants
        }, contentType: MediaTypeNames.Application.Json);
    }

    /// <summary>Initializes guild availability for the Discord host.</summary>
    internal static async Task<IResult> AvailableAsync(
        ulong guildId,
        HttpContext httpContext,
        PlaybackGuildService playbackGuildService,
        CancellationToken cancellationToken
    )
    {
        if (guildId == AppConstants.InvalidId
            || httpContext.User.HasClaim(claim => claim.Type is InternalTokenIssuer.ActorClaim or InternalTokenIssuer.GuildClaim))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var language = await playbackGuildService.EnsureAvailableAsync(guildId, cancellationToken);

        return Results.Ok(new IdentityReply<string>(language));
    }

    /// <summary>Reads premium status for the delegated guild.</summary>
    internal static async Task<IResult> PremiumAsync(
        ulong guildId,
        HttpContext httpContext,
        PlaybackGuildService playbackGuildService,
        CancellationToken cancellationToken
    )
    {
        httpContext.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;

        if (!InternalAuthentication.HasDelegatedGuild(httpContext.User, guildId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var active = await playbackGuildService.IsPremiumAsync(guildId, cancellationToken);

        return Results.Ok(new IdentityReply<bool>(active));
    }

    /// <summary>Updates the language for the delegated guild.</summary>
    internal static async Task<IResult> LanguageAsync(
        ulong guildId,
        HttpContext httpContext,
        GuildLanguageChange change,
        SetGuildLanguageUseCase setGuildLanguageUseCase,
        CancellationToken cancellationToken
    )
    {
        // Playback authorizes the live Discord command. Mobile OAuth membership is independent.
        if (!InternalAuthentication.HasDelegatedGuild(httpContext.User, guildId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var normalized = await setGuildLanguageUseCase.ExecuteAsync(guildId, change.Language, cancellationToken);

        if (normalized is null)
        {
            return Results.BadRequest();
        }

        return Results.Ok(new IdentityReply<string>(normalized));
    }
}
