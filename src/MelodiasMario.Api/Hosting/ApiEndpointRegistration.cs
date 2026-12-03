using API.Endpoints;
using API.Hosting.Configuration;
using API.Realtime;

namespace API.Hosting;

/// <summary>Registers the unchanged hub and HTTP feature routes.</summary>
internal static class ApiEndpointRegistration
{
    /// <summary>Maps the existing hub authorization and API endpoint groups.</summary>
    internal static void MapApiEndpoints(WebApplication app)
    {
        app.MapHub<MobileUpdatesHub>(ApiStartupConstants.MobileUpdatesHubPath)
            .RequireAuthorization();

        var api = app.MapGroup(ApiStartupConstants.ApiPrefix);
        api.MapGuildEndpoints()
            .MapProfileEndpoints()
            .MapAuthEndpoints()
            .MapPlayerEndpoints()
            .MapPlaybackEndpoints()
            .MapCommandEndpoints()
            .MapPlaylistEndpoints()
            .MapStatusEndpoints()
            .MapQueueEndpoints()
            .MapMusicSearchEndpoints()
            .MapDiscoveryEndpoints();
    }
}
