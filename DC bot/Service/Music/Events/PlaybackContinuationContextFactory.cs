using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music.Discovery;
using DC_bot.Interface.Service.Music.Playback;
using DC_bot.Interface.Service.Music.Presentation;
using DC_bot.Interface.Service.Music.Tracks;
using DC_bot.Interface.Service.Persistence.Playback;
using DC_bot.Service.Music.Lifecycle.Models;
using DC_bot.Service.Music.Lifecycle.Sessions;
using Lavalink4NET;
using MelodiasMario.Playback.Core.Playback;
using Microsoft.Extensions.Logging;

namespace DC_bot.Service.Music.Events;

public sealed class PlaybackContinuationContextFactory(
    IAudioService audioService,
    ICurrentTrackService currentTrackService,
    ITrackNotificationService notifications,
    IPlaybackStateRepository playbackStateRepository,
    GuildPlaybackSessions sessions,
    ITrackSerializer serializer,
    ILocalizationService localization,
    ILogger<PlaybackContinuationContextFactory> logger,
    IRecommendationService recommendations)
{
    internal IPlaybackContinuationContext Create(PlaybackSession session, IDiscordChannel channel) =>
        new DiscordPlaybackContinuation(session, channel, audioService, currentTrackService, notifications,
            playbackStateRepository, sessions, serializer, localization, logger, recommendations);
}
