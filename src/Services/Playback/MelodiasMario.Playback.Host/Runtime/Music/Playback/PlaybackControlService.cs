using System.Globalization;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Queue.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Queue;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Controls;
using MelodiasMario.Playback.Host.Runtime.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Playback;

/// <summary>
/// Inspects playback and applies audio, position, skip, previous, pause, resume, and leave controls under session ownership.
/// </summary>
/// <param name="musicQueueService">The music queue service dependency used by this boundary.</param>
/// <param name="previousTrackUseCase">Handles the corresponding playback operation.</param>
/// <param name="sessions">The sessions supplied for this operation.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="trackNotificationService">The track notification service dependency used by this boundary.</param>
/// <param name="playerConnectionService">The player connection service dependency used by this boundary.</param>
/// <param name="skipToQueueItemUseCase">Handles the corresponding playback operation.</param>
/// <param name="leaveVoiceChannelUseCase">Disables persistent voice before owned cleanup and batch closure.</param>
/// <param name="lifecycleOptions">The configured typed options consumed by this boundary.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="musicControls">Applies guild voting and DJ skip policy.</param>
/// <param name="continuationFactory">Binds feedback to the captured channel.</param>
/// <param name="skipTrackUseCase">Handles the corresponding playback operation.</param>
/// <param name="getCurrentTrackUseCase">Reads the active track.</param>
/// <param name="getVolumeUseCase">Reads volume without reserving control.</param>
/// <param name="setVolumeUseCase">Changes the output volume.</param>
/// <param name="pausePlaybackUseCase">Pauses the active track.</param>
/// <param name="resumePlaybackUseCase">Resumes the active track.</param>
/// <param name="seekPlaybackUseCase">Handles the seek command.</param>
/// <param name="forwardPlaybackUseCase">Handles the forward command.</param>
/// <param name="rewindPlaybackUseCase">Handles the rewind command.</param>
/// <param name="restartPlaybackUseCase">Handles the restart command.</param>
/// <param name="playbackControlPresenter">Localizes control results.</param>
/// <param name="findQueueTrackUseCase">Read-only search and post-move previews.</param>
public class PlaybackControlService(
    FindQueueTrackUseCase<ILavaLinkTrack> findQueueTrackUseCase,
    IMusicQueueService musicQueueService,
    PreviousTrackUseCase previousTrackUseCase,
    GuildPlaybackSessions sessions,
    IResponseBuilder responseBuilder,
    ILocalizationService localizationService,
    ITrackNotificationService trackNotificationService,
    IPlayerConnectionService playerConnectionService,
    SkipToQueueItemUseCase skipToQueueItemUseCase,
    LeaveVoiceChannelUseCase leaveVoiceChannelUseCase,
    IOptions<PlaybackLifecycleOptions> lifecycleOptions,
    ILogger<PlaybackControlService> logger,
    PlaybackContinuationContextFactory continuationFactory,
    SkipTrackUseCase skipTrackUseCase,
    MusicControlSettingsService musicControls,
    GetCurrentTrackUseCase getCurrentTrackUseCase,
    GetVolumeUseCase getVolumeUseCase,
    SetVolumeUseCase setVolumeUseCase,
    PausePlaybackUseCase pausePlaybackUseCase,
    ResumePlaybackUseCase resumePlaybackUseCase,
    SeekPlaybackUseCase seekPlaybackUseCase,
    ForwardPlaybackUseCase forwardPlaybackUseCase,
    RewindPlaybackUseCase rewindPlaybackUseCase,
    RestartPlaybackUseCase restartPlaybackUseCase,
    PlaybackControlPresenter playbackControlPresenter) : IPlaybackControlService
{

    /// <inheritdoc />
    public async Task<PlaybackControlResult> NowPlayingAsync(
        IDiscordMessage message,
        CancellationToken cancellationToken = default)
    {
        var guildId = message.Channel.Guild.Id;
        var outcome = await getCurrentTrackUseCase.ExecuteAsync(guildId, cancellationToken);
        return playbackControlPresenter.NowPlaying(guildId, outcome);
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> VolumeAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? value,
        CancellationToken cancellationToken = default)
    {
        var guildId = message.Channel.Guild.Id;
        var outcome = string.IsNullOrWhiteSpace(value)
            ? await getVolumeUseCase.ExecuteAsync(guildId, cancellationToken)
            : await setVolumeUseCase.ExecuteAsync(GetControlTarget(guildId, member), value, cancellationToken);
        return playbackControlPresenter.Volume(guildId, outcome);
    }

    private static PlaybackControlTarget GetControlTarget(ulong guildId, IDiscordMember? member)
    {
        var voice = member?.VoiceState?.Channel;
        return new PlaybackControlTarget(guildId, voice?.Guild.Id, voice?.Id);
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> SeekAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string position,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guildId = message.Channel.Guild.Id;
        var outcome = await seekPlaybackUseCase.ExecuteAsync(GetControlTarget(guildId, member),
            position, cancellationToken: cancellationToken);
        return playbackControlPresenter.Position(guildId, CommandNames.Seek, outcome);
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> SeekAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string position,
        Guid expectedPlaybackOperationId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guildId = message.Channel.Guild.Id;
        var outcome = await seekPlaybackUseCase.ExecuteAsync(GetControlTarget(guildId, member),
            position, expectedPlaybackOperationId, cancellationToken);
        return playbackControlPresenter.Position(guildId, CommandNames.Seek, outcome);
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> ForwardAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string seconds,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guildId = message.Channel.Guild.Id;
        var outcome = await forwardPlaybackUseCase.ExecuteAsync(GetControlTarget(guildId, member),
            seconds, cancellationToken);
        return playbackControlPresenter.Position(guildId, CommandNames.Forward, outcome);
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> RewindAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string seconds,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guildId = message.Channel.Guild.Id;
        var outcome = await rewindPlaybackUseCase.ExecuteAsync(GetControlTarget(guildId, member),
            seconds, cancellationToken);
        return playbackControlPresenter.Position(guildId, CommandNames.Rewind, outcome);
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> RestartAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guildId = message.Channel.Guild.Id;
        var outcome = await restartPlaybackUseCase.ExecuteAsync(GetControlTarget(guildId, member),
            cancellationToken);
        return playbackControlPresenter.Position(guildId, CommandNames.Restart, outcome);
    }

    /// <summary>Runs an audio command in the user's existing voice session under an exclusive reservation.</summary>
    private async Task<PlaybackControlResult> ExecuteAudioCommandAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string operation,
        Func<PlaybackSession, ControlReservation, Task<PlaybackControlResult>> action,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guildId = message.Channel.Guild.Id;
        var (player, channel, _, valid) = await playerConnectionService.TryGetAndValidateExistingPlayerAsync(
            message, member?.VoiceState?.Channel, cancellationToken);

        if (!valid || player is null || channel is null)
        {
            return RejectAudioCommand(guildId, ValidationErrorKeys.BotIsNotConnectedError);
        }

        if (channel.Guild.Id != guildId
            || player.VoiceChannelId != channel.Id)
        {
            return RejectAudioCommand(guildId, LocalizationKeys.PlaybackWrongVoiceChannel);
        }

        var session = sessions.Capture(guildId, player);

        if (session is null)
        {
            return RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackSuperseded);
        }

        ControlReservation? reservation = null;
        try
        {
            reservation = sessions.ReserveControl(session, operation);
            return await action(session, reservation);
        }
        catch (PlaybackSessionExpiredException)
        {
            return RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackSuperseded);
        }
        catch (PlaybackOperationBusyException)
        {
            return RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackBusy);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Audio command outcome uncertain. Guild={GuildId} Operation={Operation}", guildId, operation);
            return RejectAudioCommand(guildId, LocalizationKeys.PlaybackAudioOutcomeUnknown);
        }
        finally
        {
            if (reservation is not null)
            {
                sessions.ReleaseControl(reservation);
            }
        }
    }

    /// <summary>Builds an expected localized audio-command rejection without an external side effect.</summary>
    private PlaybackControlResult RejectAudioCommand(ulong guildId, string key)
    {
        return PlaybackControlResult.Failed(localizationService.Get(guildId, key), key);
    }

    /// <summary>
    /// Pauses the validated player and persists playback position and pause state.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<PlaybackControlResult> PauseAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        var guildId = message.Channel.Guild.Id;
        var outcome = await pausePlaybackUseCase.ExecuteAsync(GetControlTarget(guildId, member), cancellationToken);
        return playbackControlPresenter.PauseState(guildId, outcome, paused: true);
    }

    /// <summary>
    /// Resumes the validated player and persists updated playback state.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<PlaybackControlResult> ResumeAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        var guildId = message.Channel.Guild.Id;
        var outcome = await resumePlaybackUseCase.ExecuteAsync(GetControlTarget(guildId, member), cancellationToken);
        return playbackControlPresenter.PauseState(guildId, outcome, paused: false);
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
        return SkipCoreAsync(message, member, null, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> SkipVotedAttemptAsync(
        IDiscordMessage message,
        IDiscordMember member,
        Guid attempt,
        CancellationToken cancellationToken = default)
    {
        return SkipCoreAsync(message, member, attempt, cancellationToken);
    }

    /// <summary>Applies a manual skip or a maintenance vote bound to its original attempt.</summary>
    private async Task<PlaybackControlResult> SkipCoreAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        Guid? expectedAttempt,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (connection, channel, guildId, isValid) = await playerConnectionService.TryGetAndValidateExistingPlayerAsync(message, member?.VoiceState?.Channel, cancellationToken: cancellationToken);

        if (!isValid || connection is null || channel is null)
        {
            return PlaybackControlResult.Failed("Could not resolve an active Lavalink player.", ValidationErrorKeys.BotIsNotConnectedError);
        }

        var session = sessions.Capture(guildId, connection);

        if (session is null)
        {
            return PlaybackControlResult.Failed("Playback session expired.", ValidationErrorKeys.PlaybackSuperseded);
        }

        try
        {
            PlaybackControlResult? vote = null;
            var result = await skipTrackUseCase.ExecuteAsync(sessions.ToCore(session),
                () => channel.Guild.Id == guildId ? member?.VoiceState?.Channel?.Id : null, expectedAttempt, async token =>
                {
                    vote = await musicControls.EvaluateSkipAsync(session, message, member, token, expectedAttempt.HasValue);
                    return vote is null;
                }, continuationFactory.Create(session, message.Channel), cancellationToken);

            switch (result?.Status)
            {
                case null:
                    return vote!;
                case PlaybackControlStatus.NoTrack:
                    await trackNotificationService.SendValidationAsync(message.Channel, LocalizationKeys.SkipCommandError, cancellationToken);
                    return RejectAudioCommand(guildId, LocalizationKeys.SkipCommandError);
                case PlaybackControlStatus.WrongVoiceChannel:
                    return RejectAudioCommand(guildId, LocalizationKeys.PlaybackWrongVoiceChannel);
                case PlaybackControlStatus.Superseded:
                    return RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackSuperseded);
                case PlaybackControlStatus.Busy:
                    return RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackBusy);
                case PlaybackControlStatus.OutcomeUnknown:
                    logger.LogWarning(result.Failure, "Unconfirmed skip outcome for guild {GuildId}", guildId);
                    return RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackOutcomeUnknown);
                case PlaybackControlStatus.PersistencePending:
                    return new PlaybackControlResult(true, "Playback state reconciliation is pending.", ValidationErrorKeys.PlaybackStatePending);
                case PlaybackControlStatus.Applied:
                    break;
                default:
                    return RejectAudioCommand(guildId, ValidationErrorKeys.LavalinkError);
            }

            if (!sessions.IsCurrent(session))
            {
                throw new PlaybackSessionExpiredException();
            }

            logger.LogInformation("Skip requested for guild {GuildId}. Current playback stopped.", guildId);
            var started = session.Player.CurrentTrack;
            var response = started is null
                ? localizationService.Get(guildId, LocalizationKeys.SkipCommandResponse)
                : localizationService.Get(guildId, LocalizationKeys.SkipDesignNext,
                    MelodiasMario.Playback.Host.Discord.Common.Presentation.DiscordTextSanitizer.EscapeMentions(started.Title), PlaybackControlPresenter.FormatPlaybackTimestamp(started.Duration));
            return PlaybackControlResult.Succeeded(response);
        }
        catch (PlaybackSessionExpiredException)
        {
            return PlaybackControlResult.Failed("Playback session expired.", ValidationErrorKeys.PlaybackSuperseded);
        }
        catch (PlaybackOperationBusyException)
        {
            return PlaybackControlResult.Failed("Another playback operation is active.", ValidationErrorKeys.PlaybackBusy);
        }
        catch (Exception ex)
        {
            logger.LavalinkOperationFailed(ex, "SkipAsync");
            return PlaybackControlResult.Failed("Lavalink operation failed.", ValidationErrorKeys.LavalinkError);
        }
    }

    /// <summary>
    /// Starts the preceding canonical item in the active batch, reporting when no earlier item is available.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The discord member? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<PlaybackControlResult> PreviousAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (connection, channel, guildId, valid) = await playerConnectionService.TryGetAndValidateExistingPlayerAsync(message, member?.VoiceState?.Channel, cancellationToken: cancellationToken);

        if (!valid || connection is null || channel is null)
        {
            return PlaybackControlResult.Failed("Could not resolve an active Lavalink player.", ValidationErrorKeys.BotIsNotConnectedError);
        }

        var session = sessions.Capture(guildId, connection);

        if (session is null)
        {
            return PlaybackControlResult.Failed("Playback session expired.", ValidationErrorKeys.PlaybackSuperseded);
        }

        try
        {
            var result = await previousTrackUseCase.ExecuteAsync(sessions.ToCore(session),
                continuationFactory.Create(session, message.Channel).Feedback, cancellationToken);
            return result.Status switch
            {
                PlaybackStartStatus.Started => PlaybackControlResult.Succeeded("Previous track started."),
                PlaybackStartStatus.StartedStatePending => new PlaybackControlResult(true, "Playback started; state reconciliation is pending.", ValidationErrorKeys.PlaybackStatePending),
                PlaybackStartStatus.Unknown => new PlaybackControlResult(true, "Playback outcome is being reconciled.", ValidationErrorKeys.PlaybackOutcomeUnknown),
                PlaybackStartStatus.Superseded => PlaybackControlResult.Failed("Previous track was superseded.", ValidationErrorKeys.PlaybackSuperseded),
                PlaybackStartStatus.Busy => PlaybackControlResult.Failed("Another playback operation is active.", ValidationErrorKeys.PlaybackBusy),
                PlaybackStartStatus.Empty => PlaybackControlResult.Failed(localizationService.Get(guildId, LocalizationKeys.PreviousCommandError), LocalizationKeys.PreviousCommandError),
                _ => PlaybackControlResult.Failed("Previous track was not started.", ValidationErrorKeys.LavalinkError)
            };
        }
        catch (PlaybackSessionExpiredException)
        {
            return PlaybackControlResult.Failed("Playback session expired.", ValidationErrorKeys.PlaybackSuperseded);
        }
        catch (PlaybackOperationBusyException)
        {
            return PlaybackControlResult.Failed("Another playback operation is active.", ValidationErrorKeys.PlaybackBusy);
        }
        catch (Exception ex)
        {
            logger.LavalinkOperationFailed(ex, "PreviousAsync");
            return PlaybackControlResult.Failed("Lavalink operation failed.", ValidationErrorKeys.LavalinkError);
        }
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
        var channel = member?.VoiceState?.Channel;

        if (channel is null)
        {
            await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.UserNotInVoiceChannel, cancellationToken);
            return;
        }

        var guildId = channel.Guild.Id;
        var leaving = leaveVoiceChannelUseCase.ExecuteAsync(guildId, null, CancellationToken.None);
        try
        {
            var result = await leaving.WaitAsync(lifecycleOptions.Value.LeaveDeadline);

            if (result?.FullySucceeded != true)
            {
                await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.LavalinkError, cancellationToken);
            }
        }
        catch (TimeoutException ex)
        {
            logger.LogWarning(ex, "Leave cleanup is pending. Guild={GuildId}", guildId);
            _ = ObserveLeaveAsync(leaving);
            await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.LavalinkError, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Leave cleanup failed. Guild={GuildId}", guildId);
            await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.LavalinkError, cancellationToken);
        }

        async Task ObserveLeaveAsync(Task<LeaveResult?> task)
        {
            try
            {
                await task.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Late leave cleanup failed. Guild={GuildId}", guildId);
            }
        }
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> QueueCommandAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string operation,
        string arguments,
        CancellationToken cancellationToken = default)
    {
        var guildId = message.Channel.Guild.Id;

        if (operation == "queuefind")
        {
            var found = await findQueueTrackUseCase.ExecuteAsync(guildId, arguments, cancellationToken);
            if (found is null)
            {
                return RejectAudioCommand(guildId, LocalizationKeys.QueueCommandInvalid);
            }

            var lines = string.Join("\n", found.Select(item => $"{item.Key}. {item.Value}"));
            return PlaybackControlResult.Succeeded(localizationService.Get(guildId,
                found.Count == 0 ? LocalizationKeys.QueueFindCommandEmpty : LocalizationKeys.QueueFindCommandResult, lines));
        }

        var parts = arguments.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var required = operation == "move" ? 2 : 1;

        if (operation is not ("remove" or "move" or "skipto")
            || parts.Length != required
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var from)
            || from < 1)
        {
            return RejectAudioCommand(guildId, LocalizationKeys.QueueCommandInvalid);
        }

        var to = 0;

        if (operation == "move"
            && (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out to) || to < 1))
        {
            return RejectAudioCommand(guildId, LocalizationKeys.QueueCommandInvalid);
        }

        return await ExecuteAudioCommandAsync(message, member, operation, async (session, reservation) =>
        {
            if (operation == "remove")
            {
                var removed = await sessions.MutateAsync(session,
                    () => musicQueueService.RemoveAt(guildId, from, cancellationToken));
                sessions.ValidateControl(session, reservation);
                return removed.Success
                    ? PlaybackControlResult.Succeeded(localizationService.Get(guildId, LocalizationKeys.RemoveCommandResult,
                        from, removed.RemovedTrackTitle ?? "?", removed.QueueSize))
                    : RejectAudioCommand(guildId, LocalizationKeys.QueueCommandChanged);
            }

            if (operation == "move")
            {
                var moved = await sessions.MutateAsync(session,
                    () => musicQueueService.MoveToIndex(guildId, from - 1, to - 1, cancellationToken));
                sessions.ValidateControl(session, reservation);
                if (!moved.Success)
                {
                    return RejectAudioCommand(guildId, LocalizationKeys.QueueCommandChanged);
                }

                var response = localizationService.Get(guildId, LocalizationKeys.MoveCommandResult, from, to);
                try
                {
                    var preview = await findQueueTrackUseCase.ExecuteAsync(guildId, null, cancellationToken) ?? [];
                    sessions.ValidateControl(session, reservation);
                    response += localizationService.Get(guildId, LocalizationKeys.QueueCommandPreview,
                        string.Join("\n", preview.Select(item => $"{item.Key}. {item.Value}")));
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "Queue moved but order preview unavailable. Guild={GuildId}", guildId);
                }

                return PlaybackControlResult.Succeeded(response);
            }

            var started = await skipToQueueItemUseCase.ExecuteAsync(sessions.ToCore(session), reservation, from,
                token => musicControls.CanSkipDirectlyAsync(session, message, member, token),
                continuationFactory.Create(session, message.Channel).Feedback, cancellationToken);
            if (started is null)
            {
                return RejectAudioCommand(guildId, LocalizationKeys.MusicVoteRequired);
            }

            return started.Status switch
            {
                PlaybackStartStatus.Started => PlaybackControlResult.Succeeded(
                    localizationService.Get(guildId, LocalizationKeys.SkipToCommandResult, from)),
                PlaybackStartStatus.Busy or PlaybackStartStatus.Empty => RejectAudioCommand(guildId, LocalizationKeys.QueueCommandChanged),
                PlaybackStartStatus.Superseded => RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackSuperseded),
                PlaybackStartStatus.StartedStatePending => RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackStatePending),
                PlaybackStartStatus.Unknown => RejectAudioCommand(guildId, ValidationErrorKeys.PlaybackOutcomeUnknown),
                _ => RejectAudioCommand(guildId, ValidationErrorKeys.LavalinkError)
            };
        }, cancellationToken);
    }

}
