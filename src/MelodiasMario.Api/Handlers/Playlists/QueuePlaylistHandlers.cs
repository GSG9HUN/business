using API.Requests.Playlists;
using API.Responses.Playlists;
using HttpResults = Microsoft.AspNetCore.Http.Results;
using MelodiasMario.Application.Playlists.Commands;
using MelodiasMario.Application.Playlists.Models;
using MelodiasMario.Interface.Service.Persistence.MobileApps;

namespace API.Handlers.Playlists;


/// <summary>Creates atomic saved playlists from immutable, authorized queue-occurrence snapshots.</summary>
public static class QueuePlaylistHandlers
{
    private const string GuildRouteItemKey = "guildId";
    private const string InvalidPlaylistNameErrorCode = "InvalidPlaylistName";
    private const string InvalidQueueSnapshotErrorCode = "InvalidQueueSnapshot";
    private const string QueueSnapshotUnavailableErrorCode = "QueueSnapshotUnavailable";
    private const string InvalidSnapshotTrackErrorCode = "InvalidSnapshotTrack";
    private const string PlaylistLimitReachedErrorCode = "PlaylistLimitReached";
    private const string PlaylistAlreadyExistsErrorCode = "PlaylistAlreadyExists";


    /// <summary>Validates every captured occurrence before creating the playlist and all tracks in one transaction.</summary>
    public static async Task<IResult> CreateAsync(
        HttpContext httpContext,
        CreateQueuePlaylistRequest request,
        IMobileAppUserRepository userRepository,
        CreatePlaylistFromQueueUseCase createPlaylistFromQueueUseCase,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)httpContext.Items[GuildRouteItemKey]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, userRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var result = await createPlaylistFromQueueUseCase.ExecuteAsync(
            guildId,
            request.PlaylistName,
            request.TrackUrls,
            request.QueueItemIds,
            cancellationToken
        );

        return result.Status switch
        {
            QueuePlaylistCreationStatus.InvalidPlaylistName => HttpResults.BadRequest(new { ErrorCode = InvalidPlaylistNameErrorCode }),
            QueuePlaylistCreationStatus.InvalidQueueSnapshot => HttpResults.BadRequest(new { ErrorCode = InvalidQueueSnapshotErrorCode }),
            QueuePlaylistCreationStatus.QueueSnapshotUnavailable => HttpResults.BadRequest(new { ErrorCode = QueueSnapshotUnavailableErrorCode }),
            QueuePlaylistCreationStatus.InvalidSnapshotTrack => HttpResults.BadRequest(new
            {
                ErrorCode = InvalidSnapshotTrackErrorCode,
                TrackNumber = result.TrackNumber!.Value
            }),
            QueuePlaylistCreationStatus.PlaylistLimitReached => HttpResults.Conflict(new { ErrorCode = PlaylistLimitReachedErrorCode }),
            QueuePlaylistCreationStatus.PlaylistAlreadyExists => HttpResults.Conflict(new { ErrorCode = PlaylistAlreadyExistsErrorCode }),
            _ => HttpResults.Created(
                $"/api/playlists/{result.Id}",
                new PlaylistSummaryResponse(
                    result.Id!.Value.ToString(),
                    result.Name!,
                    result.TrackCount,
                    result.DurationSeconds,
                    result.ArtworkUri
                )
            )
        };
    }
}
