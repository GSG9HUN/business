using Lavalink4NET;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Events;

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
