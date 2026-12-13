using System.Globalization;
using DC_bot.Constants;
using DC_bot.Helper;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music.Presentation;
using DC_bot.Interface.Service.Music.Tracks;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Queue.Models;
using Microsoft.Extensions.Logging;

namespace DC_bot.Service.Music.Playback;

/// <summary>Formats messages only after the queue or playback operation has succeeded.</summary>
internal sealed class DiscordPlaybackFeedback(
    IDiscordChannel channel,
    ITrackNotificationService notifications,
    ITrackSerializer serializer,
    ILocalizationService localization,
    ILogger logger) : IPlaybackFeedback
{
    public void Report(Exception exception, Guid operationId, string phase) =>
        logger.LogWarning("Playback phase {Phase} failed for guild {GuildId}, operation {OperationId} ({ExceptionType})",
            phase, channel.Guild.Id, operationId, exception.GetType().Name);

    public Task NowPlayingAsync(string serializedTrack, long itemId, TimeSpan? position, CancellationToken cancellationToken)
    {
        var track = serializer.Deserialize(serializedTrack, itemId);
        return notifications.NotifyNowPlayingAsync(channel, track, position ?? track.StartPosition ?? TimeSpan.Zero, track.Duration, cancellationToken);
    }

    public Task QueuedAsync(QueueItemToEnqueue first, int count, bool priority, CancellationToken cancellationToken)
    {
        var guildId = channel.Guild.Id;
        var track = serializer.Deserialize(first.TrackIdentifier);
        var text = priority
            ? localization.Get(guildId, LocalizationKeys.PlayNextCommandQueued, count,
                DiscordTextSanitizer.EscapeMentions(track.Title), track.Duration.ToString(@"m\:ss", CultureInfo.InvariantCulture))
            : count > 1 ? localization.Get(guildId, LocalizationKeys.PlayCommandListAddedQueue)
            : $"{localization.Get(guildId, LocalizationKeys.PlayCommandMusicAddedQueue)} {track.Author} - {track.Title}";
        return notifications.SendSafeAsync(channel, text, priority ? "PlayNext.Queued" : "PlaybackQueued", cancellationToken);
    }
}
