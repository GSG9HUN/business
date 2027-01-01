using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Exceptions.Music;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Playback;

/// <summary>Adapts Discord and mobile requests and presents the resulting operation status.</summary>
public sealed class PlaybackRequestService(
    PlayTrackUseCase playTrackUseCase,
    PlayNextTrackUseCase playNextTrackUseCase,
    ITrackNotificationService trackNotificationService,
    IPlayerConnectionService playerConnectionService,
    IPlaybackEventHandlerService playbackEventHandlerService,
    GuildPlaybackSessions sessions,
    ILogger<PlaybackRequestService> logger,
    ISearchPickerHandler searchPicker,
    IRecommendationService recommendations,
    ILocalizationService localization,
    ITrackSerializer serializer) : IPlaybackRequestService
{
    /// <inheritdoc />
    public Task<PlaybackStartResult> PlayAsyncUrl(
        IDiscordChannel voiceStateChannel,
        Uri url,
        IDiscordMessage message,
        TrackSearchMode trackSearchMode,
        string? requestedBy = null,
        CancellationToken cancellationToken = default) =>
        PlayAsync(voiceStateChannel, url.ToString(), message, trackSearchMode, requestedBy, false, cancellationToken);

    /// <inheritdoc />
    public Task<PlaybackStartResult> PlayAsyncQuery(
        IDiscordChannel voiceStateChannel,
        string query,
        IDiscordMessage message,
        TrackSearchMode trackSearchMode,
        string? requestedBy = null,
        CancellationToken cancellationToken = default) =>
        PlayAsync(voiceStateChannel, query, message, trackSearchMode, requestedBy, false, cancellationToken);

    /// <inheritdoc />
    public Task<PlaybackStartResult> PlayNextAsync(
        IDiscordChannel voiceStateChannel,
        string query,
        IDiscordMessage message,
        TrackSearchMode searchMode,
        string requestedBy,
        CancellationToken cancellationToken = default) =>
        PlayAsync(voiceStateChannel, query, message, searchMode, requestedBy, true, cancellationToken);

    private async Task<PlaybackStartResult> PlayAsync(IDiscordChannel voiceChannel, string query, IDiscordMessage message,
        TrackSearchMode searchMode, string? requestedBy, bool priority, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var request = new PlaybackRequest(message.Channel.Guild.Id, message.Author.Id, message.Author.Username, requestedBy,
            query, TrackSearchModeNames.Serialize(searchMode) ?? nameof(TrackSearchMode.None));
        var feedback = new DiscordPlaybackFeedback(message.Channel, trackNotificationService, serializer, localization, logger);
        var context = new DiscordPlaybackRequestContext(voiceChannel, message, playerConnectionService, playbackEventHandlerService,
            trackNotificationService, searchPicker, recommendations, sessions, serializer, feedback);
        var outcome = priority
            ? await playNextTrackUseCase.ExecuteAsync(request, context, cancellationToken)
            : await playTrackUseCase.ExecuteAsync(request, context, cancellationToken);

        if (outcome.Notify && !cancellationToken.IsCancellationRequested)
        {
            await SendOutcomeAsync(message, outcome.Result, cancellationToken);
        }

        if (outcome.LoadFailed && !priority)
        {
            throw new TrackLoadException(query, "Track not found or load failed.");
        }

        return outcome.Result;
    }

    private async Task SendOutcomeAsync(
        IDiscordMessage message,
        PlaybackStartResult result,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = result.Status switch
        {
            PlaybackStartStatus.QueueFull => ValidationErrorKeys.QueueCapacityExceeded,
            PlaybackStartStatus.StartedStatePending => ValidationErrorKeys.PlaybackStatePending,
            PlaybackStartStatus.Unknown => ValidationErrorKeys.PlaybackOutcomeUnknown,
            PlaybackStartStatus.Superseded => ValidationErrorKeys.PlaybackSuperseded,
            PlaybackStartStatus.Busy => ValidationErrorKeys.PlaybackBusy,
            PlaybackStartStatus.NotStarted or PlaybackStartStatus.Empty => ValidationErrorKeys.LavalinkError,
            _ => null
        };

        if (key is null)
        {
            return;
        }

        try
        {
            await trackNotificationService.SendValidationAsync(message.Channel, key, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning("Outcome notification failed. OperationId: {OperationId}, GuildId: {GuildId}, Phase: {Phase}, Category: {Category}, ExceptionType: {ExceptionType}", result.OperationId, message.Channel.Guild.Id, "Notification", "Notification", exception.GetType().Name);
        }
    }
}
