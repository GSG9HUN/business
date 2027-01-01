using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Playlists.Api.Features.Realtime;

/// <summary>Maps playlist event routes to their handlers and filters.</summary>
public static class PlaylistEventEndpoint
{
    private const string RealtimeRoute = "/internal/v1/playlists/realtime/{guildId}";

    /// <summary>
    /// Maps the playlist event endpoints to the given web application.
    /// </summary>
    /// <param name="app">The web application to map the endpoints to.</param>
    public static void MapPlaylistEvents(this WebApplication app)
    {
        app.MapGet(RealtimeRoute, PlaylistEventHandlers.ReadAsync)
            .RequireAuthorization(InternalAuthentication.Policy);
    }
}
