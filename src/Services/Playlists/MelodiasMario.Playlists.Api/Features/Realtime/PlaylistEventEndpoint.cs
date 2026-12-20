using System.Security.Claims;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Contracts.Realtime;
using MelodiasMario.Playlists.Persistence.Messaging;

namespace MelodiasMario.Playlists.Api.Features.Realtime;

/// <summary>
/// Endpoints for playlist events, used by the mobile gateway to receive real-time updates about playlists.
/// </summary>
public static class PlaylistEventEndpoint
{
    /// <summary>
    /// Maps the playlist event endpoints to the given web application.
    /// </summary>
    /// <param name="app">The web application to map the endpoints to.</param>
    public static void MapPlaylistEvents(this WebApplication app)
    {
        app.MapGet("/internal/v1/playlists/realtime/{guildId}", ReadAsync)
            .RequireAuthorization(InternalAuthentication.Policy);
    }

    private static async Task<IResult> ReadAsync(
        ulong guildId, long? after, ClaimsPrincipal user, HttpContext http,
        PlaylistOutboxRepository repository, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";

        if (!user.HasClaim("iss", "mobile-gateway") || user.HasClaim(c => c.Type is "sub" or "actor_id" or "guild_id"))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (guildId == 0 || after is < 0)
        {
            return Results.BadRequest();
        }

        var page = await repository.ReadAsync(guildId, after, ct);

        return Results.Ok(new PlaylistEventPage(guildId, page.Head, page.Events.Select(e => new PlaylistEventEnvelope(e.Version, e.PlaylistId, e.EventName)).ToArray()));
    }
}
