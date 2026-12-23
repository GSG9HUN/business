using System.Security.Claims;
using MelodiasMario.Discovery.Persistence.Favorites;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Features;

public static class FavoriteRealtimeEndpoints
{
    private const int MaximumBatchSize = 250;

    public static void MapFavoriteRealtime(this WebApplication app)
    {
        app.MapPost("/internal/v1/discovery/realtime/favorites", ReadAsync)
            .RequireAuthorization(InternalAuthentication.Policy);
    }

    private static async Task<IResult> ReadAsync(
        ulong[] userIds,
        ClaimsPrincipal user,
        FavoriteRevisionReader favoriteRevisionReader,
        CancellationToken cancellationToken)
    {
        if (!user.HasClaim("iss", "mobile-gateway")
            || user.HasClaim(claim =>
                claim.Type is "sub" or "actor_id" or "guild_id"))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (userIds.Length is 0 or > MaximumBatchSize || userIds.Contains(0UL))
        {
            return Results.BadRequest();
        }

        var revisions = await favoriteRevisionReader.ReadAsync(
            userIds.Distinct().ToArray(),
            cancellationToken
        );

        return Results.Ok(revisions);
    }
}
