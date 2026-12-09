using System.Net;
using API.Handlers.Playlists;
using API.Handlers;
using API.Validation;
using DC_bot.Repositories.Playlists.Remote;
using MelodiasMario.Identity.Core.Guilds.Models;

namespace API.Endpoints;

/// <summary>
/// Registers the playlist HTTP routes and their authorization and validation filters.
/// </summary>
public static class PlaylistEndpoints
{

    /// <summary>
    /// Registers this feature&apos;s routes, handler bindings, authorization, and endpoint filters on the supplied route group.
    /// </summary>
    /// <param name="group">The group value for this operation.</param>
    /// <param name="remoteOwner">Delegate the signed mobile actor only when routing to Playlists.</param>
    /// <returns>The supplied route group for additional endpoint registration.</returns>
    public static RouteGroupBuilder MapPlaylistEndpoints(this RouteGroupBuilder group, bool remoteOwner = false)
    {
        var routes = remoteOwner ? group.MapGroup("").AddEndpointFilter(DelegateAsync) : group;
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
        if (!ApiUserContext.TryGetDiscordUserId(http, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        using var delegation = PlaylistDelegation.MobileRequest(userId);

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
