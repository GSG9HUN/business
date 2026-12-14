using DSharpPlus.Entities;
using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lavalink;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music;

/// <summary>
/// Exposes music commands through connection, request, queue, and playback-control services.
/// </summary>
/// <param name="filterService">Composes and confirms filter state under existing session ownership.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="playbackStateRepository">The playback state repository dependency used by this boundary.</param>
/// <param name="trackNotificationService">The track notification service dependency used by this boundary.</param>
/// <param name="playerConnectionService">The player connection service dependency used by this boundary.</param>
/// <param name="playbackEventHandlerService">The playback event handler service dependency used by this boundary.</param>
/// <param name="playbackRequestService">The playback request service dependency used by this boundary.</param>
/// <param name="lavalinkNodeConnectionService">The lavalink node connection service dependency used by this boundary.</param>
/// <param name="joinVoiceChannelUseCase">Starts waiting playback after a validated join.</param>
/// <param name="continuationFactory">Binds feedback to the response channel.</param>
/// <param name="sessions">The sessions supplied for this operation.</param>
/// <param name="playbackControlService">The playback control service dependency used by this boundary.</param>
public class LavaLinkService(
    ILogger<LavaLinkService> logger,
    IPlaybackStateRepository playbackStateRepository,
    ITrackNotificationService trackNotificationService,
    IPlayerConnectionService playerConnectionService,
    IPlaybackEventHandlerService playbackEventHandlerService,
    IPlaybackRequestService playbackRequestService,
    ILavalinkNodeConnectionService lavalinkNodeConnectionService,
    JoinVoiceChannelUseCase joinVoiceChannelUseCase,
    PlaybackContinuationContextFactory continuationFactory,
    GuildPlaybackSessions sessions,
    IPlaybackControlService playbackControlService,
    IPlaybackFilterService filterService) : ILavaLinkService
{
    /// <inheritdoc />
    public Task<PlaybackControlResult> FiltersAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? arguments,
        CancellationToken cancellationToken = default)
    {
        return filterService.FiltersAsync(message, member, arguments, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> BassBoostAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? level,
        CancellationToken cancellationToken = default)
    {
        return filterService.BassBoostAsync(message, member, level, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> SpeedAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? multiplier,
        CancellationToken cancellationToken = default)
    {
        return filterService.SpeedAsync(message, member, multiplier, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> PitchAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? multiplier,
        CancellationToken cancellationToken = default)
    {
        return filterService.PitchAsync(message, member, multiplier, cancellationToken);
    }


    /// <inheritdoc />
    public Task<PlaybackControlResult> NowPlayingAsync(
        IDiscordMessage message,
        CancellationToken cancellationToken = default)
    {
        return playbackControlService.NowPlayingAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> VolumeAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? value,
        CancellationToken cancellationToken = default)
    {
        return playbackControlService.VolumeAsync(message, member, value, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> SeekAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string position,
        CancellationToken cancellationToken = default)
    {
        return playbackControlService.SeekAsync(message, member, position, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> SeekAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string position,
        Guid expectedPlaybackOperationId,
        CancellationToken cancellationToken = default)
    {
        return playbackControlService.SeekAsync(message, member, position, expectedPlaybackOperationId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> ForwardAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string seconds,
        CancellationToken cancellationToken = default)
    {
        return playbackControlService.ForwardAsync(message, member, seconds, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> RewindAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string seconds,
        CancellationToken cancellationToken = default)
    {
        return playbackControlService.RewindAsync(message, member, seconds, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> RestartAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        return playbackControlService.RestartAsync(message, member, cancellationToken);
    }


    /// <inheritdoc />
    public event Func<IDiscordChannel, DiscordEmbed, Task> TrackStarted { add => trackNotificationService.TrackStarted += value; remove => trackNotificationService.TrackStarted -= value; }

    /// <summary>
    /// Initializes guild-specific persisted music state for subsequent commands.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <returns>A task representing completion of this operation.</returns>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    public async Task Init(ulong guildId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await playbackStateRepository.GetOrCreateAsync(guildId, cancellationToken);
        logger.LogDebug("Music services initialized for guild {GuildId}.", guildId);
    }

    /// <summary>
    /// Connects the configured Discord or Lavalink runtime boundary and propagates connection failures.
    /// </summary>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await lavalinkNodeConnectionService.ConnectAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Delegates URL playback to the request service using the supplied voice and response context.
    /// </summary>
    /// <param name="voiceStateChannel">The Discord channel used by the operation.</param>
    /// <param name="url">The url supplied for this operation.</param>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="trackSearchMode">The track search mode supplied for this operation.</param>
    /// <param name="requestedBy">The requested by supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public Task<PlaybackStartResult> PlayAsyncUrl(
        IDiscordChannel voiceStateChannel,
        Uri url,
        IDiscordMessage message,
        TrackSearchMode trackSearchMode,
        string? requestedBy = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return playbackRequestService.PlayAsyncUrl(voiceStateChannel, url, message, trackSearchMode, requestedBy, cancellationToken);
    }

    /// <summary>
    /// Delegates query playback to the request service using the supplied voice and response context.
    /// </summary>
    /// <param name="voiceStateChannel">The Discord channel used by the operation.</param>
    /// <param name="query">The query supplied for this operation.</param>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="trackSearchMode">The track search mode supplied for this operation.</param>
    /// <param name="requestedBy">The requested by supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public Task<PlaybackStartResult> PlayAsyncQuery(
        IDiscordChannel voiceStateChannel,
        string query,
        IDiscordMessage message,
        TrackSearchMode trackSearchMode,
        string? requestedBy = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return playbackRequestService.PlayAsyncQuery(voiceStateChannel, query, message, trackSearchMode, requestedBy, cancellationToken);
    }

    /// <summary>
    /// Pauses the validated player and persists playback position and pause state.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public Task<PlaybackControlResult> PauseAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return playbackControlService.PauseAsync(message, member, cancellationToken);
    }

    /// <summary>
    /// Resumes the validated player and persists updated playback state.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public Task<PlaybackControlResult> ResumeAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return playbackControlService.ResumeAsync(message, member, cancellationToken);
    }

    /// <summary>
    /// Stops and completes the current attempt, then advances without relying on a later SDK Stopped event.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public Task<PlaybackControlResult> SkipAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return playbackControlService.SkipAsync(message, member, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Starts the preceding canonical item in the active batch, reporting when no earlier item is available.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public Task<PlaybackControlResult> PreviousAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return playbackControlService.PreviousAsync(message, member, cancellationToken);
    }

    /// <summary>
    /// Runs shared leave cleanup and closes the active batch after all applicable cleanup phases succeed.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task LeaveVoiceChannel(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await playbackControlService.LeaveVoiceChannel(message, member, cancellationToken);
    }

    /// <summary>
    /// Joins and validates the player&apos;s channel, registers completion handling, and attempts to start the next waiting item.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="textChannel">The Discord channel used by the operation.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<PlaybackStartResult> StartPlayingQueue(
        IDiscordMessage message,
        IDiscordChannel textChannel,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await joinVoiceChannelUseCase.ExecuteAsync(message.Channel.Guild.Id, async token =>
        {
            var (connection, _, guildId, valid) = await playerConnectionService.TryJoinAndValidateAsync(message, member?.VoiceState?.Channel, token);
            if (!valid || connection is null)
            {
                return null;
            }

            return sessions.ToCore(sessions.Capture(guildId, connection) ?? throw new PlaybackSessionExpiredException());
        }, session =>
        {
            var current = sessions.ResolvePlayerSession(session) ?? throw new PlaybackSessionExpiredException();
            playbackEventHandlerService.RegisterPlaybackFinishedHandler(session.GuildId, current.Player, textChannel);
        }, session => continuationFactory.Create(sessions.ResolvePlayerSession(session) ?? throw new PlaybackSessionExpiredException(), textChannel).Feedback,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> QueueCommandAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string operation,
        string arguments,
        CancellationToken cancellationToken = default)
    {
        return playbackControlService.QueueCommandAsync(message, member, operation, arguments, cancellationToken);
    }

}
