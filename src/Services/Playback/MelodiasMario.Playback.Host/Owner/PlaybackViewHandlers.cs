using System.Net;
using System.Security.Claims;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Contracts.Owner.V1;
using MelodiasMario.Playback.Contracts.Owner.V1.Constants;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Core.Views;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Handles playback view requests and maps responses to the HTTP contract.</summary>
internal static class PlaybackViewHandlers
{
    /// <summary>Decodes a bounded batch of track identifiers.</summary>
    internal static IResult Tracks(TrackSelection request, ITrackMetadataDecoder decoder)
    {
        if (request.GuildId == AppConstants.InvalidId
            || request.Identifiers is null
            || request.Identifiers.Length > PlaybackReadLimits.MaximumBatchSize)
        {
            return Results.BadRequest();
        }

        var tracks = request.Identifiers.Select(decoder.Decode)
            .Select(PlaybackViewMapper.Track)
            .ToArray();

        return Wrap(request.GuildId, tracks);
    }

    /// <summary>Reads the current audio filters.</summary>
    internal static async Task<IResult> EffectsAsync(
        ulong guildId,
        IPlaybackView view,
        CancellationToken ct
    )
    {
        var filters = await view.ReadFiltersAsync(guildId, ct);
        return Wrap(guildId, new
        {
            Filters = filters
        });
    }

    /// <summary>Reads the guild player state.</summary>
    internal static async Task<IResult> StateAsync(
        ulong guildId,
        IPlaybackView view,
        CancellationToken ct
    )
    {
        return Wrap(guildId, PlaybackViewMapper.State(await view.StateAsync(guildId, ct)));
    }

    /// <summary>Reads the requested page of presets.</summary>
    internal static async Task<IResult> PresetsAsync(
        ulong guildId,
        int page,
        IPlaybackView view,
        CancellationToken ct
    )
    {
        return Wrap(guildId, PlaybackViewMapper.Presets(await view.PresetsAsync(guildId, page, ct)));
    }

    /// <summary>Reads the queued items scoped to the guild.</summary>
    internal static async Task<IResult> QueueAsync(
        ulong guildId,
        IQueueView queue,
        CancellationToken ct
    )
    {
        return QueueView(guildId, await queue.GetQueuedItemsAsync(guildId, ct));
    }

    /// <summary>Reads the display queue for the guild.</summary>
    internal static async Task<IResult> DisplayAsync(
        ulong guildId,
        IQueueView queue,
        CancellationToken ct
    )
    {
        return QueueView(guildId, await queue.GetDisplayItemsAsync(guildId, ct));
    }

    /// <summary>Reads selected queue occurrences within the request limit.</summary>
    internal static async Task<IResult> SelectionAsync(
        QueueSelection request,
        IQueueView queue,
        CancellationToken ct
    )
    {
        if (request.GuildId == AppConstants.InvalidId
            || request.Ids is null
            || request.Ids.Length > PlaybackReadLimits.MaximumBatchSize)
        {
            return Results.BadRequest();
        }

        var rows = await queue.GetSnapshotItemsAsync(request.GuildId, request.Ids, ct);
        return Wrap(request.GuildId, rows.Select(PlaybackViewMapper.QueueItem));
    }

    /// <summary>Reads playback presence for the requested guilds.</summary>
    internal static async Task<IResult> PresenceAsync(
        PresenceSelection request,
        IGuildStatusReader status,
        CancellationToken ct
    )
    {
        if (request.GuildIds is null
            || request.GuildIds.Length > PlaybackReadLimits.MaximumBatchSize
            || request.GuildIds.Contains(AppConstants.InvalidId))
        {
            return Results.BadRequest();
        }

        var statuses = await status.GetByGuildIdsAsync(request.GuildIds, ct);
        return Results.Ok(statuses.ToDictionary(entry => entry.Key, entry => PlaybackViewMapper.Presence(entry.Value)));
    }

    /// <summary>Reads settings for a delegated actor.</summary>
    internal static async Task<IResult> SettingsAsync(
        ulong guildId,
        ClaimsPrincipal user,
        IGuildSettingsReader settings,
        CancellationToken ct
    )
    {
        if (!TryActor(user, guildId, out var actor))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var snapshot = await settings.ExecuteAsync(guildId, actor, ct);
            return Wrap(guildId, PlaybackViewMapper.Settings(snapshot));
        }
        catch (HttpRequestException error) when (error.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
        {
            return Results.StatusCode((int)error.StatusCode.Value);
        }
    }

    /// <summary>Captures the authorized queue selection.</summary>
    internal static async Task<IResult> CaptureAsync(
        QueueCaptureRequest request,
        ClaimsPrincipal user,
        CaptureQueueUseCase captureQueue,
        CancellationToken ct
    )
    {
        if (!TryActor(user, request.GuildId, out var actor))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var capture = await captureQueue.ExecuteAsync(
            request.GuildId,
            actor,
            request.RequestId,
            request.Name,
            request.QueueItemIds,
            request.TrackUrls,
            ct
        );

        return Wrap(request.GuildId, PlaybackViewMapper.Capture(capture));
    }

    /// <summary>Changes repeat mode after validating the actor.</summary>
    internal static async Task<IResult> RepeatAsync(
        RepeatRequest request,
        HttpContext http,
        ClaimsPrincipal user,
        IPlaybackView view,
        CancellationToken ct
    )
    {
        if (!TryActor(user, request.GuildId, out var actor)
            || actor != request.UserId)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        using var origin = new CommandEventScope(request.GuildId, OperationHeader.Read(http));
        var result = await view.SetRepeatAsync(request.GuildId, actor, request.Mode, ct);
        return Wrap(request.GuildId, (int)result);
    }

    /// <summary>Excludes foreign rows without hiding valid queue items.</summary>
    private static IResult QueueView(ulong guildId, IReadOnlyList<QueueItemRecord> rows)
    {
        var items = rows.Where(row => row.GuildId == guildId)
            .Select(PlaybackViewMapper.QueueItem)
            .ToArray();

        return Wrap(guildId, items);
    }

    /// <summary>Includes the guild scope in the owner response.</summary>
    private static IResult Wrap<T>(ulong guildId, T value) => Results.Ok(new GuildView<T>(guildId, value));

    /// <summary>Requires the delegated actor to match the requested guild.</summary>
    private static bool TryActor(ClaimsPrincipal user, ulong guildId, out ulong actor) =>
        ulong.TryParse(user.FindFirstValue(InternalTokenIssuer.ActorClaim), out actor) && actor != AppConstants.InvalidId
        && InternalAuthentication.HasDelegatedGuild(user, guildId);
}
