namespace MelodiasMario.Playlists.Api.Features.PlaylistSnapshot;

/// <summary>Maps playlist snapshot routes to their handlers and filters.</summary>
public static class PlaylistSnapshotEndpoints
{
    /// <summary>Maps the playlist snapshot routes.</summary>
    internal static void MapOperations(RouteGroupBuilder group)
    {
        group.MapPost("", PlaylistSnapshotHandlers.CreateAsync);
        group.MapGet("", PlaylistSnapshotHandlers.ReadAsync);
    }
}
