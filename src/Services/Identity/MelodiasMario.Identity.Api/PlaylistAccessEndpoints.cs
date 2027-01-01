using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Maps playlist access routes to their handlers and filters.</summary>
internal static class PlaylistAccessEndpoints
{
    private const string AccessRoute = "/internal/v1/identity/playlists/{guildId}/access";

    /// <summary>Requires an authenticated internal caller before resolving playlist access.</summary>
    internal static void MapPlaylistAccess(this WebApplication app)
    {
        app.MapGet(AccessRoute, PlaylistAccessHandlers.ReadAsync)
            .RequireAuthorization(InternalAuthentication.Policy);
    }
}
