using MelodiasMario.MobileGateway.Public.Requests.Playlists;
using MelodiasMario.MobileGateway.Public.Responses.Playlists;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Playlists;

public static class QueuePlaylistHandlers
{
    public static async Task<IResult> CreateAsync(
        HttpContext httpContext,
        CreateQueuePlaylistRequest request,
        IdentityClient identity,
        PlaybackOwnerTransport playback,
        PlaylistClient playlists,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (!PlaylistName.TryNormalize(request.PlaylistName, out var name))
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = "InvalidPlaylistName"
            });
        }

        var keys = httpContext.Request.Headers["Idempotency-Key"];
        var requestId = keys.Count == 0 ? Guid.NewGuid().ToString("N") : keys.ToString();

        if (keys.Count > 1 || string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128 || requestId.Any(char.IsControl))
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = "InvalidIdempotencyKey"
            });
        }

        httpContext.Response.Headers["Idempotency-Key"] = requestId;
        var capture = new QueueCaptureRequest(guildId, requestId, name, request.QueueItemIds?.ToArray(), request.TrackUrls?.ToArray());
        var result = await playback.ReadAsync<QueueCaptureReply>("capture", guildId, cancellationToken, capture, userId);
        if (result.ErrorCode is null)
        {
            var saved = await playlists.SaveAsync(guildId, requestId, name, result.Items, cancellationToken);
            if (saved.PlaylistId is long id)
            {
                return HttpResults.Created($"/api/playlists/{id}", new PlaylistSummaryResponse(
                    id.ToString(), name, result.Items.Length, result.Duration, result.ArtworkUri));
            }
            result = result with
            {
                ErrorCode = saved.ErrorCode
            };
        }

        return result.ErrorCode switch
        {
            "InvalidSnapshotTrack" => HttpResults.BadRequest(new { result.ErrorCode, result.TrackNumber }),
            "InvalidQueueSnapshot" or "QueueSnapshotUnavailable" or "InvalidPlaylistName" =>
                HttpResults.BadRequest(new
                {
                    result.ErrorCode
                }),
            _ => HttpResults.Conflict(new { result.ErrorCode })
        };
    }
}
