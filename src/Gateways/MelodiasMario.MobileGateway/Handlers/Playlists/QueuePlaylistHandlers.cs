using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Core.Playlists;
using MelodiasMario.MobileGateway.Public.Requests.Playlists;
using MelodiasMario.MobileGateway.Public.Responses.Playlists;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Playlists;

/// <summary>Adapts authenticated mobile queue saves to the cross-owner capture workflow.</summary>
public static class QueuePlaylistHandlers
{
    private const string InvalidKey = "InvalidIdempotencyKey";
    private const string InvalidName = "InvalidPlaylistName";
    private const string InvalidTrack = "InvalidSnapshotTrack";
    private const string InvalidSnapshot = "InvalidQueueSnapshot";
    private const string UnavailableSnapshot = "QueueSnapshotUnavailable";

    /// <summary>Echoes the operation key before owner I/O so clients can retry an ambiguous submission.</summary>
    public static async Task<IResult> CreateAsync(
        HttpContext httpContext,
        CreateQueuePlaylistRequest request,
        IdentityClient identity,
        SaveQueuePlaylist saveQueuePlaylist,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (!PlaylistName.TryNormalize(request.PlaylistName, out var name))
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = InvalidName
            });
        }

        var keys = httpContext.Request.Headers[IdempotencyKeys.Header];
        var requestId = keys.Count == HttpConstants.NoValues ? Guid.NewGuid().ToString("N") : keys.ToString();

        if (keys.Count > HttpConstants.SingleValueCount
            || string.IsNullOrWhiteSpace(requestId)
            || requestId.Length > IdempotencyKeys.MaximumLength
            || requestId.Any(char.IsControl))
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = InvalidKey
            });
        }

        httpContext.Response.Headers[IdempotencyKeys.Header] = requestId;
        var result = await saveQueuePlaylist.ExecuteAsync(
            guildId,
            userId,
            requestId,
            name,
            request.QueueItemIds,
            request.TrackUrls,
            cancellationToken
        );

        if (result.PlaylistId is long id)
        {
            var summary = new PlaylistSummaryResponse(id.ToString(), name, result.TrackCount, result.Duration, result.ArtworkUri);
            return HttpResults.Created($"/api/playlists/{id}", summary);
        }

        return result.ErrorCode switch
        {
            InvalidTrack => HttpResults.BadRequest(new { result.ErrorCode, result.TrackNumber }),
            InvalidSnapshot or UnavailableSnapshot or InvalidName => HttpResults.BadRequest(new { result.ErrorCode }),
            _ => HttpResults.Conflict(new { result.ErrorCode })
        };
    }
}
