using MelodiasMario.MobileGateway.Handlers.Playlists;
using MelodiasMario.MobileGateway.Public.Validation;

namespace MelodiasMario.MobileGateway.Endpoints;

/// <summary>Maps playlist routes to their handlers and filters.</summary>
public static class PlaylistEndpoints
{
    /// <summary>Maps the playlist routes.</summary>
    public static RouteGroupBuilder MapPlaylistEndpoints(this RouteGroupBuilder group)
    {
        var routes = group.MapGroup("")
            .AddEndpointFilter(PlaylistFilters.DelegateAsync);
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
}
