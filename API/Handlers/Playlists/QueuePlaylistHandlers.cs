using API.Requests.Playlists;
using API.Responses.Playlists;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playlists.Core.Playlists;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.Playlists;

/// <summary>Creates atomic saved playlists from immutable, authorized queue-occurrence snapshots.</summary>
public static class QueuePlaylistHandlers
{

    /// <summary>Validates every captured occurrence before creating the playlist and all tracks in one transaction.</summary>
    public static async Task<IResult> CreateAsync(
        HttpContext httpContext,
        CreateQueuePlaylistRequest request,
        IMobileAppUserRepository userRepository,
        CreatePlaylistFromQueueUseCase createPlaylistFromQueueUseCase,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(
            httpContext, userRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (!PlaylistName.TryNormalize(request.PlaylistName, out var name))
        {
            return HttpResults.BadRequest(new { ErrorCode = "InvalidPlaylistName" });
        }

        var keys = httpContext.Request.Headers["Idempotency-Key"];
        var requestId = keys.Count == 0 ? Guid.NewGuid().ToString("N") : keys.ToString();

        if (keys.Count > 1 || string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128 || requestId.Any(char.IsControl))
        {
            return HttpResults.BadRequest(new { ErrorCode = "InvalidIdempotencyKey" });
        }

        httpContext.Response.Headers["Idempotency-Key"] = requestId;
        QueueSnapshotResult result;

        try
        {
            result = await createPlaylistFromQueueUseCase.ExecuteAsync(
                guildId, userId, requestId, name, request.QueueItemIds, request.TrackUrls, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HttpResults.StatusCode(StatusCodes.Status504GatewayTimeout);
        }
        catch (HttpRequestException exception) when (exception.StatusCode is System.Net.HttpStatusCode.Forbidden
            or System.Net.HttpStatusCode.ServiceUnavailable or System.Net.HttpStatusCode.NotFound)
        {
            return HttpResults.StatusCode((int)exception.StatusCode.Value);
        }
        catch (HttpRequestException)
        {
            return HttpResults.StatusCode(StatusCodes.Status502BadGateway);
        }

        if (result.PlaylistId is long id)
        {
            return HttpResults.Created($"/api/playlists/{id}", new PlaylistSummaryResponse(
                id.ToString(), name, result.Count, result.Duration, result.ArtworkUri));
        }

        return result.ErrorCode switch
        {
            "InvalidSnapshotTrack" => HttpResults.BadRequest(new { result.ErrorCode, result.TrackNumber }),
            "InvalidQueueSnapshot" or "QueueSnapshotUnavailable" or "InvalidPlaylistName" =>
                HttpResults.BadRequest(new { result.ErrorCode }),
            _ => HttpResults.Conflict(new { result.ErrorCode })
        };
    }
}
