using MelodiasMario.MobileGateway.Services.Playback;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Discovery;

/// <summary>Serves guild-scoped discovery reads and personal favorite changes.</summary>
public static class DiscoveryHandlers
{
    /// <summary>Binds recommendations and lyrics to the source captured before the provider call.</summary>
    public static Task<IResult> ReadAsync(
        HttpContext context,
        string kind,
        IdentityClient users,
        TrackDiscoveryClient discoveryClient,
        PlaybackTrackReader currentTrackReader,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken
    ) =>
        AuthorizedAsync(context, users, async (guildId, userId) =>
        {
            if (kind == "favorites")
            {
                var page = 1;
                if (context.Request.Query.ContainsKey("page")
                    && (!int.TryParse(context.Request.Query["page"], out page) || page is < 1 or > 1000000))
                {
                    return HttpResults.BadRequest();
                }

                var result = await discoveryClient.ListAsync(userId, page, false, cancellationToken);
                var mapper = await playback.DecodeAsync(guildId, result.Items.Select(x => x.TrackIdentifier), cancellationToken);
                var tracks = result.Items.Select(item => DiscoveryTrackMapper.ToTrack(item.Id.ToString(), mapper.TryParse(item.TrackIdentifier)));
                return HttpResults.Ok(new
                {
                    Tracks = tracks,
                    HasMore = (long)page * 10 < result.Total
                });
            }

            if (kind is not ("current" or "recommendations" or "lyrics"))
            {
                return HttpResults.NotFound();
            }

            var seed = await currentTrackReader.CaptureAsync(guildId, cancellationToken);
            if (kind == "current")
            {
                var favorite = seed is null ? null : await discoveryClient.FindAsync(userId, seed, cancellationToken);
                return HttpResults.Ok(new
                {
                    FavoriteId = favorite?.Id.ToString(),
                    TrackUri = seed?.Uri
                });
            }

            if (seed is null)
            {
                return HttpResults.Ok(new
                {
                    Tracks = Array.Empty<object>(),
                    Text = (string?)null
                });
            }

            if (kind == "lyrics")
            {
                var lyrics = await discoveryClient.GetLyricsAsync(userId, seed.Encoded, cancellationToken);
                return HttpResults.Ok(new
                {
                    lyrics.Text,
                    Lines = lyrics.Lines ?? [],
                    TrackUri = seed.Uri,
                    seed.Title,
                    Artist = seed.Author
                });
            }

            var candidates = await discoveryClient.RecommendAsync(userId, seed.Source, seed.Identifier, cancellationToken);
            var metadata = await playback.DecodeAsync(guildId, candidates, cancellationToken);
            var recommendations = new List<object>();
            var seen = new HashSet<string>(StringComparer.Ordinal) { seed.Uri ?? "" };
            foreach (var encoded in candidates)
            {
                var track = metadata.TryParse(encoded);
                var uri = track?.Uri?.ToString();
                if (uri is null || !seen.Add(uri))
                {
                    continue;
                }

                recommendations.Add(DiscoveryTrackMapper.ToTrack(uri, track));
                if (recommendations.Count == 20)
                {
                    break;
                }
            }

            return HttpResults.Ok(new
            {
                Tracks = recommendations,
                TrackUri = seed.Uri
            });
        }, cancellationToken);

    public static Task<IResult> SaveAsync(HttpContext context, IdentityClient users,
        PlaybackTrackReader currentTrackReader, TrackDiscoveryClient discoveryClient, CancellationToken cancellationToken) =>
        AuthorizedAsync(context, users, async (guildId, userId) =>
        {
            var expectedUri = context.Request.Query["expectedUri"].ToString();
            var seed = await currentTrackReader.CaptureAsync(guildId, cancellationToken);
            var favorite = seed?.Uri is not null && seed.Uri == expectedUri
                ? await discoveryClient.SaveAsync(userId, seed, cancellationToken) : null;
            return favorite is null
                ? HttpResults.Conflict(new
                {
                    ErrorCode = "TrackChanged"
                })
                : HttpResults.Ok(new
                {
                    FavoriteId = favorite.Id.ToString(),
                    TrackUri = expectedUri
                });
        }, cancellationToken);

    public static Task<IResult> RemoveAsync(HttpContext context, long favoriteId, IdentityClient users,
        TrackDiscoveryClient discoveryClient, CancellationToken cancellationToken) =>
        AuthorizedAsync(context, users, async (_, userId) =>
            await discoveryClient.RemoveAsync(userId, favoriteId, cancellationToken)
                ? HttpResults.NoContent() : HttpResults.NotFound(), cancellationToken);

    private static async Task<IResult> AuthorizedAsync(HttpContext context, IdentityClient users,
        Func<ulong, ulong, Task<IResult>> operation, CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = "no-store";
        try
        {
            return await operation(guildId, userId);
        }
        catch (DiscoveryUnavailableException exception)
        {
            return HttpResults.Json(new
            {
                ErrorCode = exception.Code
            }, statusCode: exception.StatusCode);
        }
    }
}
