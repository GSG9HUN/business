using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Api.Features.Catalog;
using MelodiasMario.Playlists.Api.Features.PlaylistSnapshot;

namespace MelodiasMario.Playlists.Api;

/// <summary>Maps catalog, snapshot and recovery routes with their required admission filters.</summary>
internal static class PlaylistWriterEndpoints
{
    private const string MetadataRoute = "/internal/v1/playlists/{id:long}/metadata";
    private const string SettlementRoute = "/internal/v1/guilds/{guildId}/playlists/settle";
    private const string GuildRoute = "/internal/v1/guilds/{guildId}";
    private const string SnapshotRoute = "/playlist-snapshots";

    /// <summary>Maps catalog and snapshot routes with their required admission filters.</summary>
    internal static void MapPlaylistWriter(this WebApplication app)
    {
        app.MapGet(MetadataRoute, PlaylistCatalogHandlers.ResolveMobileAsync)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(PlaylistWriterFilters.HandleFailureAsync);

        // Recovery can only settle an immutable command. It must still work after membership expires.
        app.MapPost(SettlementRoute, PlaylistCatalogHandlers.SettleAsync)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(PlaylistWriterFilters.HandleFailureAsync);

        var guild = app.MapGroup(GuildRoute)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(PlaylistWriterFilters.HandleFailureAsync)
            .AddEndpointFilter(PlaylistWriterFilters.AdmitAsync);

        guild.MapCatalog();
        PlaylistSnapshotEndpoints.MapOperations(guild.MapGroup(SnapshotRoute));
    }
}
