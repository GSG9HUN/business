using API.Services.MusicSearch;
using MelodiasMario.Application.Discovery.Favorites;
using MelodiasMario.Application.Discovery.Models;
using MelodiasMario.Application.Discovery.Recommendations;
using MelodiasMario.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Interface.Service.Persistence.Playback;
using DiscoveryLyricsService = MelodiasMario.Application.Discovery.Lyrics.LyricsService;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.Discovery;

/// <summary>Authorizes Discovery requests and maps canonical SDK-free workflows to the unchanged HTTP representation.</summary>
public static class DiscoveryHandlers
{
    private const string GuildContextKey = "guildId";
    private const string PageQueryKey = "page";
    private const string ExpectedUriQueryKey = "expectedUri";
    private const string FavoritesKind = "favorites";
    private const string CurrentKind = "current";
    private const string RecommendationsKind = "recommendations";
    private const string LyricsKind = "lyrics";
    private const string TrackChangedErrorCode = "TrackChanged";
    private const string NoStoreCacheControl = "no-store";
    private const int MaximumFavoritePage = 1000000;
    private const int FavoritePageSize = 10;

    /// <summary>Authorizes and reads one independently retryable Discovery view without changing provider or wire semantics.</summary>
    public static async Task<IResult> ReadAsync(
        HttpContext context,
        string kind,
        IMobileAppUserRepository users,
        FavoriteService favoriteService,
        IPlaybackStateRepository playback,
        DiscoveryLyricsService lyricsService,
        RecommendationService recommendations,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)context.Items[GuildContextKey]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = NoStoreCacheControl;

        if (kind == FavoritesKind)
        {
            var page = 1;

            if (context.Request.Query.ContainsKey(PageQueryKey)
                && (!int.TryParse(context.Request.Query[PageQueryKey], out page)
                    || page is < 1 or > MaximumFavoritePage))
            {
                return HttpResults.BadRequest();
            }

            var content = await favoriteService.GetPageAsync(userId, page, clampPage: false, cancellationToken);
            var tracks = content.Items.Select(item => ToTrack(item.Id.ToString(), favoriteService.ReadTrack(item.TrackIdentifier)));
            return HttpResults.Ok(new { Tracks = tracks, HasMore = (long)page * FavoritePageSize < content.TotalItems });
        }

        var state = await playback.GetOrCreateAsync(guildId, cancellationToken);
        var seed = state.CurrentTrackIdentifier is null ? null : favoriteService.ReadTrack(state.CurrentTrackIdentifier);

        if (kind == CurrentKind)
        {
            var favorite = seed is null ? null : await favoriteService.FindAsync(userId, seed, cancellationToken);
            return HttpResults.Ok(new { FavoriteId = favorite?.Id.ToString(), TrackUri = seed?.Uri?.ToString() });
        }

        if (kind is not (RecommendationsKind or LyricsKind))
        {
            return HttpResults.NotFound();
        }

        if (seed is null)
        {
            return HttpResults.Ok(new { Tracks = Array.Empty<object>(), Text = (string?)null });
        }

        try
        {
            if (kind == LyricsKind)
            {
                var text = await lyricsService.GetAsync(state.CurrentTrackIdentifier!, cancellationToken);
                return HttpResults.Ok(new { Text = text, seed.Title, Artist = seed.Author });
            }

            if (!RecommendationService.SupportsSourceRadio(seed))
            {
                return HttpResults.Ok(new { Tracks = Array.Empty<object>() });
            }

            var candidates = await recommendations.GetSourceRadioAsync(seed, cancellationToken);
            var tracks = candidates.Select(track => ToTrack(track.Uri!.ToString(), track))
                .ToList();
            return HttpResults.Ok(new { Tracks = tracks, TrackUri = seed.Uri?.ToString() });
        }
        catch (MusicSearchException exception)
        {
            return HttpResults.Json(new { ErrorCode = exception.Code }, statusCode: exception.StatusCode);
        }
    }

    /// <summary>Saves the persisted source only when it still matches the displayed URI.</summary>
    public static async Task<IResult> SaveAsync(
        HttpContext context,
        IMobileAppUserRepository users,
        FavoriteService favoriteService,
        IPlaybackStateRepository playback,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)context.Items[GuildContextKey]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        var state = await playback.GetOrCreateAsync(guildId, cancellationToken);
        var seed = state.CurrentTrackIdentifier is null ? null : favoriteService.ReadTrack(state.CurrentTrackIdentifier);

        if (seed?.Uri is null || seed.Uri.ToString() != context.Request.Query[ExpectedUriQueryKey].ToString())
        {
            return HttpResults.Conflict(new { ErrorCode = TrackChangedErrorCode });
        }

        var item = await favoriteService.AddAsync(userId, seed, cancellationToken);
        return HttpResults.Ok(new { FavoriteId = item.Id.ToString(), TrackUri = seed.Uri.ToString() });
    }

    /// <summary>Removes only the authenticated user's favorite.</summary>
    public static async Task<IResult> RemoveAsync(
        HttpContext context,
        long favoriteId,
        IMobileAppUserRepository users,
        FavoriteService favoriteService,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)context.Items[GuildContextKey]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        return await favoriteService.RemoveAsync(userId, favoriteId, cancellationToken)
            ? HttpResults.NoContent() : HttpResults.NotFound();
    }

    /// <summary>Builds the unchanged display representation without exposing encoded source identities.</summary>
    private static object ToTrack(string id, DiscoveryTrack? track)
    {
        return new
        {
            Id = id,
            Title = track?.Title ?? string.Empty,
            Artist = track?.Author ?? string.Empty,
            Uri = track?.Uri?.ToString() ?? string.Empty,
            ThumbnailUrl = track?.ArtworkUri?.ToString(),
            DurationSeconds = track is null ? 0 : (int)Math.Clamp(track.Duration.TotalSeconds, 0, int.MaxValue)
        };
    }
}
