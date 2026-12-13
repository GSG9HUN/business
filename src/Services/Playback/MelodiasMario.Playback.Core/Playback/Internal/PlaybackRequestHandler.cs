using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Core.Playback.Internal;

/// <summary>Coordinates signed discovery, the optional user choice and one generation-bound queue write.</summary>
public sealed class PlaybackRequestHandler(
    IDiscoveryClient discoveryClient,
    ISearchPickerClient searchPickerClient,
    PickerSelections selections,
    IPlaybackStartSessions sessions,
    PlaybackQueueWriter queueWriter)
{
    public async Task<PlaybackRequestOutcome> PlayAsync(PlaybackRequest request, IPlaybackRequestContext context,
        bool priority, CancellationToken cancellationToken)
    {
        var id = request.OperationId;
        var rejected = new PlaybackStartResult(PlaybackStartStatus.NotStarted, id);
        var superseded = new PlaybackRequestOutcome(new(PlaybackStartStatus.Superseded, id));
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(request.Query) || request.GuildId == 0 || request.UserId == 0)
        {
            return new(rejected, LoadFailed: true);
        }

        var direct = Uri.TryCreate(request.Query, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
        // Register before joining or loading. An older response must never replace a newer menu.
        using var selection = direct ? null : selections.Begin(request.GuildId, request.UserId);
        if (direct)
        {
            selections.Cancel(request.GuildId, request.UserId);
        }

        PlaybackSession? session;
        try
        {
            session = await context.JoinAsync(cancellationToken);
        }
        catch (PlaybackSessionExpiredException)
        {
            return superseded;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && exception is TimeoutException or OperationCanceledException)
        {
            context.Feedback.Report(exception, id, "Join");
            return new(rejected);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (session is null)
        {
            return new(rejected, Notify: false);
        }

        if (session.GuildId != request.GuildId || !sessions.IsCurrent(session) || selection is { IsCurrent: false })
        {
            return superseded;
        }

        QueueItemToEnqueue[] items;
        try
        {
            var loaded = await discoveryClient.LoadTracksAsync(request.UserId, request.Query, request.Mode, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (!sessions.IsCurrent(session) || selection is { IsCurrent: false })
            {
                return superseded;
            }

            if (loaded.Tracks.Count == 0)
            {
                return new(rejected, LoadFailed: true);
            }

            var index = 0;
            if (!loaded.IsPlaylist && selection is not null)
            {
                var enabled = await searchPickerClient.ConfigurePickerAsync(request.UserId, null, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (!selection.IsCurrent || !sessions.IsCurrent(session))
                {
                    return superseded;
                }

                if (enabled)
                {
                    var chosen = await context.SelectAsync(session, loaded.Tracks, selection, cancellationToken);
                    cancellationToken.ThrowIfCancellationRequested();
                    if (chosen is null || chosen < 0 || chosen >= loaded.Tracks.Count)
                    {
                        return new(rejected, Notify: false);
                    }

                    index = chosen.Value;
                }
            }

            if (!sessions.IsCurrent(session) || selection is { IsCurrent: false })
            {
                return superseded;
            }

            items = loaded.IsPlaylist ? loaded.Tracks.Select(CreateItem).ToArray() : [CreateItem(loaded.Tracks[index])];

            QueueItemToEnqueue CreateItem(string encoded)
            {
                var source = context.ReadUri(encoded);
                return new(encoded, loaded.IsPlaylist ? source : direct ? request.Query : source ?? string.Empty,
                    request.Mode, request.Mention, request.DisplayName);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PlaybackSessionExpiredException)
        {
            return superseded;
        }
        catch (Exception exception)
        {
            context.Feedback.Report(exception, id, "LoadTracks");
            return new(rejected, LoadFailed: true);
        }

        var result = await queueWriter.EnqueueAsync(session, id, items, priority, context.Feedback, cancellationToken);
        return new(result);
    }
}
