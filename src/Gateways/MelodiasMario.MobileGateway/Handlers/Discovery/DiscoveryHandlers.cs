using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Core.Discovery;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Discovery;

/// <summary>Serves guild-scoped discovery reads and personal favorite changes.</summary>
public static class DiscoveryHandlers
{
    private const int FirstPage = 1;
    private const int MaximumPage = 1_000_000;
    private const string PageParameter = "page";
    private const string Favorites = "favorites";
    private const string Current = "current";
    private const string Lyrics = "lyrics";
    private const string Recommendations = "recommendations";
    private const string ExpectedUri = "expectedUri";
    private const string TrackChanged = "TrackChanged";

    /// <summary>Validates query values and maps the requested discovery projection.</summary>
    public static Task<IResult> ReadAsync(
        HttpContext context,
        string kind,
        IdentityClient users,
        DiscoveryService discovery,
        CancellationToken cancellationToken
    ) =>
        AuthorizedAsync(context, users, async (guildId, userId) =>
        {
            switch (kind)
            {
                case Favorites:
                    var page = FirstPage;

                    if (context.Request.Query.TryGetValue(PageParameter, out var value)
                        && (!int.TryParse(value, out page) || page is < FirstPage or > MaximumPage))
                    {
                        return HttpResults.BadRequest();
                    }

                    var favorites = await discovery.ListFavoritesAsync(guildId, userId, page, cancellationToken);
                    return HttpResults.Ok(new
                    {
                        Tracks = favorites.Tracks.Select(item => DiscoveryTrackMapper.ToTrack(item.Id.ToString(), item.Track)),
                        favorites.HasMore
                    });
                case Current:
                    var current = await discovery.CurrentAsync(guildId, userId, cancellationToken);
                    return HttpResults.Ok(new
                    {
                        FavoriteId = current.FavoriteId?.ToString(),
                        current.TrackUri
                    });
                case Lyrics:
                    var lyrics = await discovery.LyricsAsync(guildId, userId, cancellationToken);
                    return lyrics is { } source ? HttpResults.Ok(new
                    {
                        source.Lyrics.Text,
                        Lines = source.Lyrics.Lines ?? [],
                        TrackUri = source.Seed.Uri,
                        source.Seed.Title,
                        Artist = source.Seed.Author
                    }) : EmptyView();
                case Recommendations:
                    var recommendations = await discovery.RecommendAsync(guildId, userId, cancellationToken);
                    return recommendations is { } result ? HttpResults.Ok(new
                    {
                        Tracks = result.Tracks.Select(track => DiscoveryTrackMapper.ToTrack(track.Uri!, track)),
                        result.TrackUri
                    }) : EmptyView();
                default:
                    return HttpResults.NotFound();
            }
        }, cancellationToken);

    /// <summary>Returns a conflict when the selected track is no longer current.</summary>
    public static Task<IResult> SaveAsync(
        HttpContext context,
        IdentityClient users,
        DiscoveryService discovery,
        CancellationToken cancellationToken
    ) =>
        AuthorizedAsync(context, users, async (guildId, userId) =>
        {
            var expectedUri = context.Request.Query[ExpectedUri].ToString();
            var favoriteId = await discovery.SaveCurrentAsync(guildId, userId, expectedUri, cancellationToken);
            return favoriteId is null
                ? HttpResults.Conflict(new
                {
                    ErrorCode = TrackChanged
                })
                : HttpResults.Ok(new
                {
                    FavoriteId = favoriteId.Value.ToString(),
                    TrackUri = expectedUri
                });
        }, cancellationToken);

    /// <summary>Deletes only from the authenticated user's favorites.</summary>
    public static Task<IResult> RemoveAsync(
        HttpContext context,
        long favoriteId,
        IdentityClient users,
        ITrackDiscovery discovery,
        CancellationToken cancellationToken
    ) =>
        AuthorizedAsync(context, users, async (_, userId) =>
            await discovery.RemoveAsync(userId, favoriteId, cancellationToken)
                ? HttpResults.NoContent() : HttpResults.NotFound(), cancellationToken);

    /// <summary>Retains the shared empty response for lyrics and recommendations.</summary>
    private static IResult EmptyView() => HttpResults.Ok(new { Tracks = Array.Empty<object>(), Text = (string?)null });

    /// <summary>Checks membership before discovery and translates provider failures at the HTTP boundary.</summary>
    private static async Task<IResult> AuthorizedAsync(
        HttpContext context,
        IdentityClient users,
        Func<ulong, ulong, Task<IResult>> operation,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)context.Items[GatewayRequestKeys.GuildId]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;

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
