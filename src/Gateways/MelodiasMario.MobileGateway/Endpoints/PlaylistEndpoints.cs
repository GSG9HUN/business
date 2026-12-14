using System.Net;
using MelodiasMario.MobileGateway.Handlers;
using MelodiasMario.MobileGateway.Handlers.Playlists;
using MelodiasMario.MobileGateway.Public.Validation;

namespace MelodiasMario.MobileGateway.Endpoints;

public static class PlaylistEndpoints
{
    public static RouteGroupBuilder MapPlaylistEndpoints(this RouteGroupBuilder group)
    {
        var routes = group.MapGroup("").AddEndpointFilter(DelegateAsync);
        var guildPlaylists = routes.MapGroup("/guilds/{guildId}/playlists")
            .RequireAuthorization()
            .AddEndpointFilter<GuildIdValidationFilter>();
        guildPlaylists.MapGet("", PlaylistHandlers.ListAsync);
        guildPlaylists.MapPost("", PlaylistHandlers.CreateAsync);
        guildPlaylists.MapPost("/import", PlaylistHandlers.ImportAsync);
        guildPlaylists.MapPost("/from-queue", QueuePlaylistHandlers.CreateAsync);

        var playlists = routes.MapGroup("/playlists")
            .RequireAuthorization();
        playlists.MapGet("/{playlistId:long}", PlaylistHandlers.GetAsync);
        playlists.MapPatch("/{playlistId:long}/rename", PlaylistHandlers.RenameAsync);
        playlists.MapPatch("/{playlistId:long}/artwork", PlaylistHandlers.SetArtworkAsync);
        playlists.MapDelete("/{playlistId:long}", PlaylistHandlers.DeleteAsync);
        playlists.MapPost("/{playlistId:long}/load", PlaylistHandlers.LoadAsync);
        playlists.MapPost("/{playlistId:long}/tracks", PlaylistHandlers.AddTrackAsync);
        playlists.MapDelete("/{playlistId:long}/tracks/{trackNumber:int}", PlaylistHandlers.RemoveTrackAsync);
        return group;
    }

    private static async ValueTask<object?> DelegateAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (!ApiUserContext.TryGetDiscordUserId(http, out _))
        {
            return TypedResults.Unauthorized();
        }

        try
        {
            return await next(context);
        }
        catch (PlaylistPremiumRequiredException)
        {
            return ApiUserContext.ToGuildAccessError(http, GuildAccessStatus.PremiumRequired);
        }
        catch (HttpRequestException exception)
        {
            return TypedResults.StatusCode(exception.StatusCode switch
            {
                HttpStatusCode.Forbidden => StatusCodes.Status403Forbidden,
                HttpStatusCode.NotFound => StatusCodes.Status404NotFound,
                HttpStatusCode.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status502BadGateway
            });
        }
        catch (OperationCanceledException) when (!http.RequestAborted.IsCancellationRequested)
        {
            return TypedResults.StatusCode(StatusCodes.Status504GatewayTimeout);
        }
    }
}
