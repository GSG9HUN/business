using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Queue;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Queue.Models;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.PlaylistService;

/// <summary>Both transports enter the same live session only after snapshot retrieval and decoding.</summary>
public sealed class PlaylistPlaybackService(
    ITrackSerializer trackSerializer,
    IMusicQueueService musicQueueService,
    IPlayerConnectionService playerConnectionService,
    IPlaybackEventHandlerService playbackEventHandlerService,
    ITrackPlaybackService trackPlaybackService,
    GuildPlaybackSessions sessions,
    ILogger<PlaylistPlaybackService> logger)
{
    public async Task<(string? Error, PlaybackStartResult? Start)> EnqueueAsync(
        ulong guildId, IDiscordMessage message, IDiscordChannel? voiceChannel, IEnumerable<string> identifiers,
        PlaybackStartReason reason, Func<Task>? onQueued, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        List<QueueTrackToEnqueue> tracks;

        try
        {
            tracks = identifiers.Select(identifier => new QueueTrackToEnqueue(
                trackSerializer.Deserialize(identifier), null, null, $"<@{message.Author.Id}>", message.Author.Username)).ToList();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Invalid stored playlist track for guild {GuildId}", guildId);
            return ("InvalidPlaylistTrack", null);
        }

        if (tracks.Count == 0)
        {
            return ("EmptyPlaylist", null);
        }

        var joined = await playerConnectionService.TryJoinAndValidateAsync(message, voiceChannel, cancellationToken);

        if (!joined.isValid || joined.connection is null || joined.guildId != guildId)
        {
            return ("VoiceConnectionFailed", null);
        }

        var session = sessions.Capture(guildId, joined.connection);

        if (session is null)
        {
            return ("PlaybackSuperseded", null);
        }

        try
        {
            await sessions.MutateAsync(session, async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                await musicQueueService.EnqueueMany(guildId, tracks, cancellationToken);
                return true;
            });
        }
        catch (PlaybackSessionExpiredException)
        {
            return ("PlaybackSuperseded", null);
        }

        if (!sessions.IsCurrent(session))
        {
            return ("PlaybackSuperseded", null);
        }

        playbackEventHandlerService.RegisterPlaybackFinishedHandler(guildId, joined.connection, message.Channel);

        if (onQueued is not null)
        {
            await onQueued();
        }

        if (!sessions.IsCurrent(session))
        {
            return ("PlaybackSuperseded", null);
        }

        if (joined.connection.CurrentTrack is not null)
        {
            return (null, null);
        }

        var start = await trackPlaybackService.TryPlayNextTrackAsync(session, message.Channel, reason,
            cancellationToken: cancellationToken);
        return (null, start);
    }
}
