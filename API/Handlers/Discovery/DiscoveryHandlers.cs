using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DC_bot.Interface.Service.Persistence.Discovery;
using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Interface.Service.Persistence.Playback;
using Lavalink4NET.Tracks;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.Discovery;

/// <summary>Authorizes personal discovery reads and mutations before accessing persistence or providers.</summary>
public static class DiscoveryHandlers
{
    /// <summary>Reads one independently retryable discovery view.</summary>
    public static async Task<IResult> ReadAsync(
        HttpContext context,
        string kind,
        IMobileAppUserRepository users,
        IFavoriteRepository favorites,
        IPlaybackStateRepository playback,
        LavalinkSearchClient client,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = "no-store";

        if (kind == "favorites")
        {
            var page = 1;

            if (context.Request.Query.ContainsKey("page")
                && (!int.TryParse(context.Request.Query["page"], out page) || page is < 1 or > 1000000))
            {
                return HttpResults.BadRequest();
            }

            var count = await favorites.CountAsync(userId, cancellationToken);
            var items = await favorites.ListAsync(userId, page, cancellationToken);
            var tracks = items.Select(item => ToTrack(item.Id.ToString(), item.TrackIdentifier));
            return HttpResults.Ok(new { Tracks = tracks, HasMore = (long)page * 10 < count });
        }

        var state = await playback.GetOrCreateAsync(guildId, cancellationToken);
        var seed = state.CurrentTrackIdentifier is null ? null : Parse(state.CurrentTrackIdentifier);

        if (kind == "current")
        {
            var favorite = seed is null ? null : await favorites.FindByTrackKeyAsync(
                userId, TrackKey(seed), cancellationToken);

            return HttpResults.Ok(new { FavoriteId = favorite?.Id.ToString(), TrackUri = seed?.Uri?.ToString() });
        }

        if (kind is not ("recommendations" or "lyrics"))
        {
            return HttpResults.NotFound();
        }

        if (seed is null)
        {
            return HttpResults.Ok(new { Tracks = Array.Empty<object>(), Text = (string?)null });
        }

        try
        {
            if (kind == "lyrics")
            {
                using var lyrics = await client.GetAsync("v4/lyrics?track=" + Uri.EscapeDataString(state.CurrentTrackIdentifier!), cancellationToken);
                string? text = null;

                if (lyrics is not null)
                {
                    var root = lyrics.RootElement;
                    text = root.TryGetProperty("text", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

                    if (string.IsNullOrWhiteSpace(text)
                        && root.TryGetProperty("lines", out var lines) && lines.ValueKind == JsonValueKind.Array)
                    {
                        text = string.Join("\n", lines.EnumerateArray()
                            .Where(line => line.TryGetProperty("line", out var content) && content.ValueKind == JsonValueKind.String)
                            .Select(line => line.GetProperty("line").GetString()));
                    }
                }

                return HttpResults.Ok(new { Text = text, seed.Title, Artist = seed.Author });
            }

            var radio = seed.SourceName == "spotify" ? "sprec:mix:track:" + seed.Identifier
                : seed.SourceName == "youtube" ? "https://www.youtube.com/watch?v=" + Uri.EscapeDataString(seed.Identifier)
                    + "&list=RD" + Uri.EscapeDataString(seed.Identifier) : null;

            if (radio is null)
            {
                return HttpResults.Ok(new { Tracks = Array.Empty<object>() });
            }

            using var result = await client.GetAsync("v4/loadtracks?identifier=" + Uri.EscapeDataString(radio), cancellationToken);
            var tracks = new List<object>();

            if (result is not null && result.RootElement.TryGetProperty("data", out var data))
            {
                var entries = data.ValueKind == JsonValueKind.Array ? data
                    : data.ValueKind == JsonValueKind.Object && data.TryGetProperty("tracks", out var playlist) ? playlist : default;

                if (entries.ValueKind == JsonValueKind.Array)
                {
                    var seen = new HashSet<string>(StringComparer.Ordinal) { seed.Uri?.ToString() ?? "" };

                    foreach (var entry in entries.EnumerateArray())
                    {
                        if (!entry.TryGetProperty("encoded", out var encoded) || encoded.ValueKind != JsonValueKind.String)
                        {
                            continue;
                        }

                        var identifier = encoded.GetString()!;
                        var track = Parse(identifier);

                        if (track?.Uri is null || !seen.Add(track.Uri.ToString()))
                        {
                            continue;
                        }

                        tracks.Add(ToTrack(track.Uri.ToString(), identifier));

                        if (tracks.Count == 20)
                        {
                            break;
                        }
                    }
                }
            }

            return HttpResults.Ok(new { Tracks = tracks, TrackUri = seed.Uri?.ToString() });
        }
        catch (MusicSearchException exception)
        {
            return HttpResults.Json(new { ErrorCode = exception.Code }, statusCode: exception.StatusCode);
        }
    }

    /// <summary>Saves the persisted source only if it still matches the displayed URI.</summary>
    public static async Task<IResult> SaveAsync(
        HttpContext context,
        IMobileAppUserRepository users,
        IFavoriteRepository favorites,
        IPlaybackStateRepository playback,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        var state = await playback.GetOrCreateAsync(guildId, cancellationToken);
        var seed = state.CurrentTrackIdentifier is null ? null : Parse(state.CurrentTrackIdentifier);

        if (seed?.Uri is null || seed.Uri.ToString() != context.Request.Query["expectedUri"].ToString())
        {
            return HttpResults.Conflict(new { ErrorCode = "TrackChanged" });
        }

        var key = TrackKey(seed);
        var item = await favorites.AddAsync(userId, key, state.CurrentTrackIdentifier!, seed.Title, seed.Author, cancellationToken);
        return HttpResults.Ok(new { FavoriteId = item.Id.ToString(), TrackUri = seed.Uri.ToString() });
    }

    /// <summary>Removes only the authenticated user's favorite.</summary>
    public static async Task<IResult> RemoveAsync(
        HttpContext context,
        long favoriteId,
        IMobileAppUserRepository users,
        IFavoriteRepository favorites,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        return await favorites.RemoveAsync(userId, favoriteId, cancellationToken) ? HttpResults.NoContent() : HttpResults.NotFound();
    }

    /// <summary>Builds display metadata without exposing encoded source data.</summary>
    private static object ToTrack(string id, string identifier)
    {
        var track = Parse(identifier);
        return new { Id = id, Title = track?.Title ?? "", Artist = track?.Author ?? "",
            Uri = track?.Uri?.ToString() ?? "", ThumbnailUrl = track?.ArtworkUri?.ToString(),
            DurationSeconds = track is null ? 0 : (int)Math.Clamp(track.Duration.TotalSeconds, 0, int.MaxValue) };
    }

    /// <summary>Matches the existing bot source identity independently of playback position.</summary>
    private static string TrackKey(LavalinkTrack track) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(track.SourceName + ":" + track.Identifier)));

    /// <summary>Decodes a persisted Lavalink source.</summary>
    private static LavalinkTrack? Parse(string identifier)
    {
        try
        {
            return LavalinkTrack.Parse(identifier, null);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
