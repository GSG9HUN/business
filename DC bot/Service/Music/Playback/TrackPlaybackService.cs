using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music.Playback;
using DC_bot.Interface.Service.Music.Presentation;
using DC_bot.Interface.Service.Music.Tracks;
using DC_bot.Service.Music.Lifecycle.Models;
using DC_bot.Service.Music.Lifecycle.Sessions;
using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue.Models;
using Microsoft.Extensions.Logging;

namespace DC_bot.Service.Music.Playback;

/// <summary>Adapts favorites, playlist loads, queue progression and recovery to the same start protocol.</summary>
public sealed class TrackPlaybackService(
    TrackStarter trackStarter,
    PlaybackQueueWriter queueWriter,
    ITrackNotificationService notifications,
    ILocalizationService localization,
    ITrackSerializer serializer,
    GuildPlaybackSessions sessions,
    ILogger<TrackPlaybackService> logger) : ITrackPlaybackService
{
    private DiscordPlaybackFeedback Feedback(IDiscordChannel channel) => new(channel, notifications, serializer, localization, logger);

    /// <inheritdoc />
    public Task<PlaybackStartResult> PlayTheFoundMusicAsync(
        TrackLoadResult searchQuery,
        PlaybackSession session,
        IDiscordChannel textChannel,
        string? requestedBy,
        string? sourceQuery,
        TrackSearchMode? sourceSearchMode,
        CancellationToken cancellationToken = default,
        string? requestedByDisplayName = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var operation = Guid.NewGuid();
        if (searchQuery.IsFailed)
        {
            return Task.FromResult(new PlaybackStartResult(PlaybackStartStatus.NotStarted, operation));
        }

        var tracks = searchQuery.IsPlaylist ? searchQuery.Tracks.ToList() : searchQuery.Track is { } single ? [single] : [];
        var items = tracks.Select(track => new QueueItemToEnqueue(track.ToString(),
            searchQuery.IsPlaylist ? track.Uri?.ToString() : sourceQuery, TrackSearchModeNames.Serialize(sourceSearchMode),
            requestedBy, requestedByDisplayName)).ToArray();
        return queueWriter.EnqueueAsync(sessions.ToCore(session), operation, items, false, Feedback(textChannel), cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackStartResult> TryPlayNextTrackAsync(
        PlaybackSession session,
        IDiscordChannel textChannel,
        PlaybackStartReason reason = PlaybackStartReason.QueueNext,
        ControlReservation? reservation = null,
        CancellationToken cancellationToken = default) =>
        trackStarter.StartAsync(new(sessions.ToCore(session), Guid.NewGuid(), reason, Reservation: reservation),
            Feedback(textChannel), cancellationToken);

    /// <inheritdoc />
    public Task<PlaybackStartResult> StartExistingAsync(
        PlaybackSession session,
        IDiscordChannel textChannel,
        long queueItemId,
        PlaybackStartReason reason,
        ILavaLinkTrack? replacement = null,
        ControlReservation? reservation = null,
        PlaybackResumeOptions? resume = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var encoded = replacement is null ? null : serializer.Serialize(replacement);
        return trackStarter.StartAsync(new(sessions.ToCore(session), Guid.NewGuid(), reason, queueItemId, encoded, reservation, resume),
            Feedback(textChannel), cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackStartResult> StartQueueSelectionAsync(
        PlaybackSession session,
        IDiscordChannel channel,
        long targetId,
        IReadOnlyList<long> expectedIds,
        ControlReservation reservation,
        CancellationToken cancellationToken = default) =>
        trackStarter.StartAsync(new(sessions.ToCore(session), Guid.NewGuid(), PlaybackStartReason.SkipTo, targetId,
            Reservation: reservation, ExpectedIds: expectedIds), Feedback(channel), cancellationToken);
}
