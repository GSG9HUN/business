using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.Discovery.Contracts.Favorites;
using MelodiasMario.Discovery.Contracts.Lyrics;
using MelodiasMario.Discovery.Contracts.Recommendations;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Favorites.Models;
using MelodiasMario.Discovery.Core.Favorites.UseCases;
using MelodiasMario.Discovery.Core.Lyrics.UseCases;
using MelodiasMario.Discovery.Core.Recommendations.UseCases;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.InternalHttp.Constants;

namespace MelodiasMario.Discovery.Api.Features;

/// <summary>Handles content requests and maps responses to the HTTP contract.</summary>
internal static class ContentHandlers
{
    /// <summary>Loads tracks for an authorized Playback request.</summary>
    internal static async Task<IResult> LoadTracksAsync(
        HttpContext http,
        PlaybackLoadRequest request,
        LoadPlaybackTracksUseCase loadPlaybackTracksUseCase,
        CancellationToken ct
    )
    {
        if (!http.User.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.Playback))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var result = await loadPlaybackTracksUseCase.ExecuteAsync(request.Query, request.Mode, ct);
        return Results.Ok(new PlaybackLoadResponse(result.IsPlaylist, result.Tracks));
    }

    /// <summary>Returns plain and synchronized lyrics.</summary>
    internal static async Task<LyricsResponse> LyricsAsync(
        LyricsRequest request,
        GetLyricsUseCase getLyricsUseCase,
        CancellationToken ct
    )
    {
        var lyrics = await getLyricsUseCase.ExecuteAsync(request.Encoded, ct);
        var lines = lyrics?.Lines.Select(line => new LyricLineResponse(line.TimestampMillis, line.Text))
            .ToArray();
        return new LyricsResponse(lyrics?.Text, lines ?? []);
    }

    /// <summary>Reads radio candidates for the selected source.</summary>
    internal static async Task<RadioResponse> RecommendationsAsync(
        RadioRequest request,
        GetRecommendationsUseCase getRecommendationsUseCase,
        CancellationToken ct
    )
    {
        return new RadioResponse(await getRecommendationsUseCase.ExecuteAsync(request.Source, request.Identifier, ct));
    }

    /// <summary>Lists favorites for the authenticated subject.</summary>
    internal static Task<FavoriteResponse> ListFavoritesAsync(
        HttpContext http,
        int page,
        bool clamp,
        FavoriteUseCase favoriteUseCase
    )
    {
        return ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.List(page, clamp));
    }

    /// <summary>Resolves a favorite for playback.</summary>
    internal static Task<FavoriteResponse> PlayFavoriteAsync(
        HttpContext http,
        long id,
        FavoriteUseCase favoriteUseCase
    )
    {
        return ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.Play(id));
    }

    /// <summary>Removes the selected favorite.</summary>
    internal static Task<FavoriteResponse> RemoveFavoriteAsync(
        HttpContext http,
        long id,
        FavoriteUseCase favoriteUseCase
    )
    {
        return ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.Remove(id));
    }

    /// <summary>Saves the selected track.</summary>
    internal static Task<FavoriteResponse> SaveFavoriteAsync(
        HttpContext http,
        FavoriteSourceRequest track,
        FavoriteUseCase favoriteUseCase
    )
    {
        return ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.Save(Source(track)));
    }

    /// <summary>Checks the current track against saved favorites.</summary>
    internal static Task<FavoriteResponse> CurrentFavoriteAsync(
        HttpContext http,
        FavoriteSourceRequest track,
        FavoriteUseCase favoriteUseCase
    )
    {
        return ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.Current(Source(track)));
    }

    /// <summary>Converts the incoming track to a favorite source.</summary>
    private static FavoriteSource Source(FavoriteSourceRequest track) =>
        new(track.Source, track.Identifier, track.Encoded, track.Title, track.Author);

    /// <summary>Uses the subject validated by the content filter and projects the favorite page.</summary>
    private static async Task<FavoriteResponse> ExecuteAsync(
        HttpContext http,
        FavoriteUseCase favoriteUseCase,
        FavoriteRequest request
    )
    {
        var userId = (ulong)http.Items[typeof(FavoriteUseCase)]!;
        var result = await favoriteUseCase.ExecuteAsync(userId, request, http.RequestAborted);
        var items = result.Items.Select(item => new FavoriteItem(item.Id, item.TrackIdentifier, item.Title, item.Author)).ToArray();

        return new FavoriteResponse(items, result.Total, result.Page, result.Removed);
    }
}
