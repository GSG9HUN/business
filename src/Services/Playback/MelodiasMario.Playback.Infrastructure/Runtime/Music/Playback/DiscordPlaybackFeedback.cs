using System.Globalization;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Playback;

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
