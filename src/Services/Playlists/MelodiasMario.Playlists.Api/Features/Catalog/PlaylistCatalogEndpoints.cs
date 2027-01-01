namespace MelodiasMario.Playlists.Api.Features.Catalog;

/// <summary>Maps playlist catalog routes to their handlers and filters.</summary>
internal static class PlaylistCatalogEndpoints
{
    private const string CatalogRoute = "/playlists";
    private const string MetadataRoute = "/metadata";
    private const string TrackQueryRoute = "/tracks/query";
    private const string NameRoute = "/{id:long}/name";
    private const string ArtworkRoute = "/{id:long}/artwork";
    private const string IdRoute = "/{id:long}";
    private const string TrackPositionRoute = "/{id:long}/tracks/{position:int}";
    private const string TracksRoute = "/{id:long}/tracks";
    private const string ImportRoute = "/import";
    private const string AppendCheckRoute = "/{id:long}/append-check";
    private const string ImportCheckRoute = "/import-check";

    /// <summary>Maps the admitted guild catalog routes and the playback-only write operations.</summary>
    internal static void MapCatalog(this RouteGroupBuilder guild)
    {
        var routes = guild.MapGroup(CatalogRoute);
        routes.MapGet("", PlaylistCatalogHandlers.ListAsync);
        routes.MapGet(MetadataRoute, PlaylistCatalogHandlers.MetadataAsync);
        routes.MapPost(TrackQueryRoute, PlaylistCatalogHandlers.TracksAsync);
        routes.MapPost("", PlaylistCatalogHandlers.CreateAsync);
        routes.MapPut(NameRoute, PlaylistCatalogHandlers.RenameAsync);
        routes.MapPut(ArtworkRoute, PlaylistCatalogHandlers.ArtworkAsync);
        routes.MapDelete(IdRoute, PlaylistCatalogHandlers.DeleteAsync);
        routes.MapDelete(TrackPositionRoute, PlaylistCatalogHandlers.RemoveTrackAsync);

        var playback = routes.MapGroup("")
            .AddEndpointFilter(PlaylistCatalogFilters.RequirePlaybackAsync);

        playback.MapPost(TracksRoute, PlaylistCatalogHandlers.AppendAsync);
        playback.MapPost(ImportRoute, PlaylistCatalogHandlers.ImportAsync);
        playback.MapGet(AppendCheckRoute, PlaylistCatalogHandlers.CheckAppendAsync);
        playback.MapGet(ImportCheckRoute, PlaylistCatalogHandlers.CheckImportAsync);
    }
}
