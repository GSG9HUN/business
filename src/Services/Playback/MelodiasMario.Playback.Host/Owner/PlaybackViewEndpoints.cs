using System.Net;
using System.Security.Claims;
using Lavalink4NET.Tracks;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Contracts.Owner.V1;
using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Core.Views;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Gateway reads run after public membership checks. Writes and Discord permission queries require delegated actors.</summary>
public static class PlaybackViewEndpoints
{
    private const int PageLimit = 1000;

    public static void Map(WebApplication app)
    {
        var views = app.MapGroup("/internal/v1/playback/views")
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(context);
            });
        var reads = views.MapGroup("/read").AddEndpointFilter(async (context, next) =>
        {
            if (context.HttpContext.Request.RouteValues.TryGetValue("guildId", out var value)
                && (!ulong.TryParse(value?.ToString(), out var id) || id == 0))
            {
                return Results.BadRequest();
            }

            if (context.HttpContext.User.HasClaim(claim => claim.Type is "sub" or "actor_id" or "guild_id"))
            {
                return Results.StatusCode(403);
            }

            return await next(context);
        });
        reads.MapPost("/tracks", (TrackSelection request) =>
        {
            if (request.GuildId == 0 || request.Identifiers is null || request.Identifiers.Length > PageLimit)
            {
                return Results.BadRequest();
            }
            return Wrap(request.GuildId, request.Identifiers.Select(Decode).ToArray());
        });
        reads.MapGet("/effects/{guildId}", async (ulong guildId, IPlaybackView view, CancellationToken ct) =>
        {
            var json = (await view.StateAsync(guildId, ct)).AudioEffectsJson;
            return Wrap(guildId, new
            {
                Filters = json is null ? AudioEffectsStorageCodec.CreateDefaultFilters() : AudioEffectsStorageCodec.NormalizeDecibels(json)
            });
        });
        reads.MapGet("/state/{guildId}", async (ulong guildId, IPlaybackView view, CancellationToken ct) =>
            Wrap(guildId, await view.StateAsync(guildId, ct)));
        reads.MapGet("/presets/{guildId}", async (ulong guildId, int page, IPlaybackView view, CancellationToken ct) =>
            Wrap(guildId, await view.PresetsAsync(guildId, page, ct)));
        reads.MapGet("/queue/{guildId}", async (ulong guildId, IQueueView queue, CancellationToken ct) =>
            QueueView(guildId, await queue.GetQueuedItemsAsync(guildId, ct)));
        reads.MapGet("/display/{guildId}", async (ulong guildId, IQueueView queue, CancellationToken ct) =>
            QueueView(guildId, await queue.GetDisplayItemsAsync(guildId, ct)));
        reads.MapPost("/selection", async Task<IResult> (QueueSelection request, IQueueView queue, CancellationToken ct) =>
        {
            if (request.GuildId == 0 || request.Ids is null || request.Ids.Length > PageLimit)
            {
                return Results.BadRequest();
            }

            return Wrap(request.GuildId, await queue.GetSnapshotItemsAsync(request.GuildId, request.Ids, ct));
        });
        reads.MapPost("/presence", async Task<IResult> (PresenceSelection request, IGuildStatusReader status, CancellationToken ct) =>
        {
            if (request.GuildIds is null || request.GuildIds.Length > PageLimit || request.GuildIds.Contains(0UL))
            {
                return Results.BadRequest();
            }

            return Results.Ok(await status.GetByGuildIdsAsync(request.GuildIds, ct));
        });
        views.MapGet("/settings/{guildId}", async Task<IResult> (ulong guildId, ClaimsPrincipal user, IGuildSettingsReader settings, CancellationToken ct) =>
        {
            if (!TryActor(user, guildId, out var actor))
            {
                return Results.StatusCode(403);
            }

            try
            {
                return Wrap(guildId, await settings.ExecuteAsync(guildId, actor, ct));
            }
            catch (HttpRequestException error) when (error.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
            {
                return Results.StatusCode((int)error.StatusCode.Value);
            }
        });
        views.MapPost("/capture", async Task<IResult> (QueueCaptureRequest request, ClaimsPrincipal user, IQueueView queue, CancellationToken ct) =>
        {
            if (!TryActor(user, request.GuildId, out var actor))
            {
                return Results.StatusCode(403);
            }
            var useCase = new CaptureQueueUseCase(new SnapshotReader(queue));
            var capture = await useCase.ExecuteAsync(request.GuildId, actor, request.RequestId, request.Name,
                request.QueueItemIds, request.TrackUrls, ct);
            var result = capture.Result;
            var items = capture.Snapshot?.Tracks.Select(x => new CapturedItem(x.OccurrenceId, x.Identifier, x.Url)).ToArray();
            return Wrap(request.GuildId, new QueueCaptureReply(result.ErrorCode, result.TrackNumber, result.Duration, result.ArtworkUri, items ?? []));
        });

        views.MapPut("/repeat", async Task<IResult> (
            RepeatRequest request,
            HttpContext http,
            ClaimsPrincipal user,
            IPlaybackView view,
            CancellationToken ct
        ) =>
        {
            if (!TryActor(user, request.GuildId, out var actor) || actor != request.UserId)
            {
                return Results.StatusCode(403);
            }


            using var origin = new CommandEventScope(request.GuildId, OperationHeader.Read(http));
            return Wrap(request.GuildId, await view.SetRepeatAsync(request.GuildId, actor, request.Mode, ct));
        });
    }

    private sealed class SnapshotReader(IQueueView queue) : IQueueSnapshotReader
    {
        public async Task<IReadOnlyList<QueueOccurrence>> ReadAsync(ulong guildId, IReadOnlyCollection<long> ids, CancellationToken ct)
        {
            var result = new List<QueueOccurrence>();
            foreach (var batch in ids.Chunk(PageLimit))
            {
                foreach (var item in await queue.GetSnapshotItemsAsync(guildId, batch, ct))
                {
                    var track = Decode(item.TrackIdentifier);
                    result.Add(new QueueOccurrence(item.GuildId, item.Id, item.TrackIdentifier, track?.Uri,
                        (int)Math.Clamp(track?.Duration.TotalSeconds ?? 0, 0, int.MaxValue), track?.ArtworkUri));
                }
            }
            return result;
        }
    }

    private static TrackMetadata? Decode(string identifier)
    {
        try
        {
            var track = LavalinkTrack.Parse(identifier, null);
            return new(track.Title, track.Author, track.Identifier, track.SourceName, track.Uri?.ToString(),
                track.ArtworkUri?.ToString(), track.Duration, track.IsSeekable, track.IsLiveStream);
        }
        catch (Exception)
        {
            // Historical queue or playlist rows can contain unsupported track encodings.
            return null;
        }
    }

    // A foreign row must never leave Playback or hide the valid part of a mobile queue.
    private static IResult QueueView(ulong guildId, IReadOnlyList<QueueItemRecord> rows) =>
        Wrap(guildId, rows.Where(row => row.GuildId == guildId).ToArray());

    private static IResult Wrap<T>(ulong guildId, T value) => Results.Ok(new GuildView<T>(guildId, value));

    private static bool TryActor(ClaimsPrincipal user, ulong guildId, out ulong actor) =>
        ulong.TryParse(user.FindFirstValue("actor_id"), out actor) && actor != 0
        && InternalAuthentication.HasDelegatedGuild(user, guildId);
}
