using Lavalink4NET;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Host.Runtime.Music.Playback;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Events;

internal sealed class DiscordPlaybackContinuation(
    PlaybackSession session,
    IDiscordChannel channel,
    IAudioService audioService,
    ICurrentTrackService currentTrackService,
    ITrackNotificationService notifications,
    IPlaybackStateRepository playbackStateRepository,
    GuildPlaybackSessions sessions,
    ITrackSerializer serializer,
    ILocalizationService localization,
    ILogger<PlaybackContinuationContextFactory> logger,
    IRecommendationService recommendations) : IPlaybackContinuationContext
{
    public IPlaybackFeedback Feedback { get; } = new DiscordPlaybackFeedback(channel, notifications, serializer, localization, logger);

    public void ObserveEnded(QueueItemRecord item) => recommendations.ObserveEnded(session.GuildId, item);

    public Task TryRecommendAsync(QueueItemRecord item, CancellationToken cancellationToken) =>
        recommendations.TryEnqueueAsync(session, item, cancellationToken);

    public Task ClearCurrentAsync() =>
        currentTrackService.SetCurrentTrackAsync(session.GuildId, null, MobileRealtimeEventNames.PlaybackStopped);

    public Task NotifyEmptyAsync() => notifications.NotifyQueueEmptyAsync(channel, default);

    public Task ReportLoadFailureAsync(QueueItemRecord item) =>
        playbackStateRepository.SetCurrentTrackAsync(session.GuildId, item.TrackIdentifier, item.Id, MobileRealtimeEventNames.PlaybackLoadFailed);

    public async Task<string?> ReloadAsync(QueueItemRecord item)
    {
        if (string.IsNullOrWhiteSpace(item.SourceQuery) || !TrackSearchModeNames.TryParse(item.SourceSearchMode, out var mode))
        {
            return null;
        }

        try
        {
            var loaded = await sessions.RunTransportAsync(session, async () => await audioService.Tracks.LoadTracksAsync(item.SourceQuery, mode));
            return loaded.IsFailed ? null : (loaded.Track ?? loaded.Tracks.FirstOrDefault())?.ToString();
        }
        catch (PlaybackSessionExpiredException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Reload failed. Guild={GuildId} QueueItemId={QueueItemId}", session.GuildId, item.Id);
            return null;
        }
    }
}
