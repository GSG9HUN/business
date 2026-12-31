using System.Security.Claims;
using MelodiasMario.Discovery.Contracts.Favorites;
using MelodiasMario.Discovery.Persistence.Favorites;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Features;

/// <summary>Exposes account-scoped favorite revisions to the authorized gateway.</summary>
public static class FavoriteRealtimeEndpoints
{
    private const int MaximumBatchSize = 250;

    public static void MapFavoriteRealtime(this WebApplication app)
    {
        app.MapPost("/internal/v1/discovery/realtime/favorites", ReadAsync)
            .RequireAuthorization(InternalAuthentication.Policy);
    }

    /// <summary>Preserves the numeric response for callers that do not request operation history.</summary>
    private static async Task<IResult> ReadAsync(
        bool? includeOrigins,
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
