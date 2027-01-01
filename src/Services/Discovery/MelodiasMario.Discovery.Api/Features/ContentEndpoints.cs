using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Features;

/// <summary>Maps content routes to their handlers and filters.</summary>
public static class ContentEndpoints
{
    private const string RootRoute = "/internal/v1";
    private const string PlaybackTracksRoute = "/playback/tracks";
    private const string LyricsRoute = "/lyrics";
    private const string RecommendationsRoute = "/recommendations";
    private const string FavoritesRoute = "/me/favorites";
    private const string FavoriteIdRoute = "/{id:long}";
    private const string CurrentRoute = "/current";

    /// <summary>Registers authorized discovery routes, including plain and timed lyrics.</summary>
    public static void MapDiscoveryContent(this WebApplication app)
    {
        var content = app.MapGroup(RootRoute)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(ContentFilters.AuthorizeAsync);
        content.MapPost(PlaybackTracksRoute, ContentHandlers.LoadTracksAsync);
        content.MapPost(LyricsRoute, ContentHandlers.LyricsAsync);
        content.MapPost(RecommendationsRoute, ContentHandlers.RecommendationsAsync)
            .WithMetadata(new ContentFilters.AllowAutomaticRadio());

        var favorites = content.MapGroup(FavoritesRoute);
        favorites.MapGet("", ContentHandlers.ListFavoritesAsync);
        favorites.MapGet(FavoriteIdRoute, ContentHandlers.PlayFavoriteAsync);
        favorites.MapDelete(FavoriteIdRoute, ContentHandlers.RemoveFavoriteAsync);
        favorites.MapPost("", ContentHandlers.SaveFavoriteAsync);
        favorites.MapPost(CurrentRoute, ContentHandlers.CurrentFavoriteAsync);
    }
}
