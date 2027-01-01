using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MelodiasMario.Discovery.Contracts.Favorites;
using MelodiasMario.Discovery.Core.Favorites.UseCases;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Features;

/// <summary>Handles favorite realtime requests and maps responses to the HTTP contract.</summary>
internal static class FavoriteRealtimeHandlers
{
    /// <summary>Preserves the numeric response for callers that do not request operation history.</summary>
    internal static async Task<IResult> ReadAsync(
        bool? includeOrigins,
        ulong[] userIds,
        ClaimsPrincipal user,
        GetFavoriteRevisionsUseCase getFavoriteRevisionsUseCase,
        CancellationToken cancellationToken
    )
    {
        if (!user.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobileGateway)
            || user.HasClaim(claim =>
                claim.Type is JwtRegisteredClaimNames.Sub or InternalTokenIssuer.ActorClaim or InternalTokenIssuer.GuildClaim))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var revisions = await getFavoriteRevisionsUseCase.ExecuteAsync(userIds, cancellationToken);

        if (revisions is null)
        {
            return Results.BadRequest();
        }

        if (includeOrigins != true)
        {
            return Results.Ok(revisions.ToDictionary(pair => pair.Key, pair => pair.Value.Version));
        }

        return Results.Ok(revisions.ToDictionary(
            pair => pair.Key,
            pair => new FavoriteRevision(pair.Value.Version, pair.Value.Origins)
        ));
    }
}
