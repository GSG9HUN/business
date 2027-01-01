using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Features;

/// <summary>Maps favorite realtime routes to their handlers and filters.</summary>
public static class FavoriteRealtimeEndpoints
{
    private const string RevisionsRoute = "/internal/v1/discovery/realtime/favorites";

    /// <summary>Maps the favorite realtime routes.</summary>
    public static void MapFavoriteRealtime(this WebApplication app)
    {
        app.MapPost(RevisionsRoute, FavoriteRealtimeHandlers.ReadAsync)
            .RequireAuthorization(InternalAuthentication.Policy);
    }
}
