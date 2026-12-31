using System.Globalization;
using MelodiasMario.Discovery.Contracts;
using MelodiasMario.Discovery.Contracts.Favorites;
using MelodiasMario.Discovery.Contracts.Lyrics;
using MelodiasMario.Discovery.Contracts.Recommendations;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Favorites.Models;
using MelodiasMario.Discovery.Core.Favorites.UseCases;
using MelodiasMario.Discovery.Core.Lyrics.UseCases;
using MelodiasMario.Discovery.Core.Recommendations.UseCases;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.InternalHttp.Security;
using Npgsql;

namespace MelodiasMario.Discovery.Api.Features;

/// <summary>Only signed, user-scoped requests can touch favorites. Autoplay may request radio as Playback alone.</summary>
public static class ContentEndpoints
{
    /// <summary>Registers authorized discovery routes, including plain and timed lyrics.</summary>
    public static void MapDiscoveryContent(this WebApplication app)
    {
        var content = app.MapGroup("/internal/v1").RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(AuthorizeAsync);
        content.MapPost("/playback/tracks", async (HttpContext http, PlaybackLoadRequest request,
            LoadPlaybackTracksUseCase loadPlaybackTracksUseCase, CancellationToken ct) =>
        {
            if (!http.User.HasClaim("iss", "playback"))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            var result = await loadPlaybackTracksUseCase.ExecuteAsync(request.Query, request.Mode, ct);
            return Results.Ok(new PlaybackLoadResponse(result.IsPlaylist, result.Tracks));
        });
        content.MapPost("/lyrics", async (LyricsRequest request, GetLyricsUseCase getLyricsUseCase, CancellationToken ct) =>
        {
            var lyrics = await getLyricsUseCase.ExecuteAsync(request.Encoded, ct);
            var lines = lyrics?.Lines.Select(line => new LyricLineResponse(line.TimestampMillis, line.Text))
                .ToArray();
            return new LyricsResponse(lyrics?.Text, lines ?? []);
        });

        content.MapPost("/recommendations", async (RadioRequest request, GetRecommendationsUseCase getRecommendationsUseCase, CancellationToken ct) =>
            new RadioResponse(await getRecommendationsUseCase.ExecuteAsync(request.Source, request.Identifier, ct)))
            .WithMetadata(new AllowAutomaticRadio());

        var favorites = content.MapGroup("/me/favorites");
        favorites.MapGet("", (HttpContext http, int page, bool clamp, FavoriteUseCase favoriteUseCase) =>
            ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.List(page, clamp)));
        favorites.MapGet("/{id:long}", (HttpContext http, long id, FavoriteUseCase favoriteUseCase) =>
            ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.Play(id)));
        favorites.MapDelete("/{id:long}", (HttpContext http, long id, FavoriteUseCase favoriteUseCase) =>
            ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.Remove(id)));
        favorites.MapPost("", (HttpContext http, FavoriteSourceRequest track, FavoriteUseCase favoriteUseCase) =>
            ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.Save(Source(track))));
        favorites.MapPost("/current", (HttpContext http, FavoriteSourceRequest track, FavoriteUseCase favoriteUseCase) =>
            ExecuteAsync(http, favoriteUseCase, new FavoriteRequest.Current(Source(track))));
    }

    private static FavoriteSource Source(FavoriteSourceRequest track) =>
        new(track.Source, track.Identifier, track.Encoded, track.Title, track.Author);

    private static async Task<FavoriteResponse> ExecuteAsync(HttpContext http, FavoriteUseCase favoriteUseCase, FavoriteRequest request)
    {
        var userId = (ulong)http.Items[typeof(FavoriteUseCase)]!;
        var result = await favoriteUseCase.ExecuteAsync(userId, request, http.RequestAborted);
        var items = result.Items.Select(item => new FavoriteItem(item.Id, item.TrackIdentifier, item.Title, item.Author)).ToArray();
        return new FavoriteResponse(items, result.Total, result.Page, result.Removed);
    }

    private static async ValueTask<object?> AuthorizeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = "no-store";
        var playback = http.User.HasClaim("iss", "playback");
        var subjects = http.User.FindAll("sub").ToArray();
        if ((!playback && !http.User.HasClaim("iss", "mobile-gateway")) || http.User.HasClaim(c => c.Type is "guild_id" or "actor_id"))
        {
            return Results.StatusCode(403);
        }

        if (subjects.Length == 1 && ulong.TryParse(subjects[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId) && userId != 0)
        {
            http.Items[typeof(FavoriteUseCase)] = userId;
        }
        else if (!playback || subjects.Length != 0 || http.GetEndpoint()?.Metadata.GetMetadata<AllowAutomaticRadio>() is null)
        {
            return Results.StatusCode(403);
        }

        try
        {
            return await next(context);
        }
        catch (ArgumentException)
        {
            return Results.BadRequest();
        }
        catch (MusicSearchException exception)
        {
            return Results.Json(new DiscoveryError(exception.Code), statusCode: exception.StatusCode);
        }
        catch (Exception exception) when (!http.RequestAborted.IsCancellationRequested && exception is NpgsqlException or TimeoutException)
        {
            return Results.Json(new DiscoveryError("DiscoveryUnavailable"), statusCode: 503);
        }
    }

    private sealed class AllowAutomaticRadio;
}
