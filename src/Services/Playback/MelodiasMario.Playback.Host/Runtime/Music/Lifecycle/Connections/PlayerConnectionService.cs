using Lavalink4NET;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lavalink;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Cleanup;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Connections;

/// <summary>
/// Resolves and validates players while observing late joins and coordinating failed-join cleanup.
/// </summary>
/// <remarks>A caller deadline stops waiting but does not prove that the SDK join had no remote effect. Late completion is observed and failed or superseded players are cleaned up through the lifecycle coordinator.</remarks>
/// <param name="playbackStateRepository">Publishes the observed player output volume after joining.</param>
/// <param name="audioService">The audio service dependency used by this boundary.</param>
/// <param name="lavalinkNodeConnectionService">The lavalink node connection service dependency used by this boundary.</param>
/// <param name="cleanupDisconnectedPlayerUseCase">Reconciles owned players removed from the SDK before another join.</param>
/// <param name="validationService">The validation service dependency used by this boundary.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
/// <param name="guildBotStatusRepository">The guild bot status repository dependency used by this boundary.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="sessions">The sessions supplied for this operation.</param>
/// <param name="recovery">Checks remote ownership before cleaning up a locally invalid player.</param>
/// <param name="gatewayRecovery">The gateway recovery supplied for this operation.</param>
/// <param name="playbackCleanupService">The playback cleanup service supplied for this operation.</param>
/// <param name="recoverPlaybackUseCase">The playback recovery service supplied for this operation.</param>
/// <param name="options">The configured typed options consumed by this boundary.</param>
/// <param name="filterService">Restores acknowledged filters before publishing a replacement player.</param>
/// <param name="retryPolicy">The injected joined-player readiness policy.</param>
public sealed class PlayerConnectionService(
    IAudioService audioService,
    ILavalinkNodeConnectionService lavalinkNodeConnectionService,
    CleanupDisconnectedPlayerUseCase cleanupDisconnectedPlayerUseCase,
    IValidationService validationService,
    IResponseBuilder responseBuilder,
    IGuildBotStatusRepository guildBotStatusRepository,
    ILogger<PlayerConnectionService> logger,
    GuildPlaybackSessions sessions,
    DiscordPlaybackRecoveryService gatewayRecovery,
    PlayerRecovery recovery,
    LavalinkCleanupAdapter playbackCleanupService,
    RecoverPlaybackUseCase recoverPlaybackUseCase,
    IOptions<PlaybackLifecycleOptions> options,
    PlayerConnectionRetryPolicy retryPolicy,
    IPlaybackFilterService filterService,
    IAudioEffectCodec audioCodec,
    IPlaybackStateRepository playbackStateRepository) : IPlayerConnectionService
{
    private readonly LavalinkPlaybackAdapter _adapter = new(
        audioService, sessions.Players, retryPolicy, lavalinkNodeConnectionService.ConnectAsync,
        async (player, token) => (await validationService.ValidateConnectionAsync(player, token)).IsValid,
        filterService.RestoreAsync, (guild, candidate, neverJoined) =>
            playbackCleanupService.CleanupAsync(guild, candidate, neverJoined, recovery: true));

    internal PlayerConnection<PlaybackFilterState> Connection => new(sessions.Store, _adapter, LoadAudioAsync);

    private async Task<(float? Volume, PlaybackFilterState? Filters)> LoadAudioAsync(ulong guild, CancellationToken ct)
    {
        var state = await playbackStateRepository.GetOrCreateAsync(guild, ct);
        var filters = string.IsNullOrWhiteSpace(state.AudioEffectsJson) ? null :
            audioCodec.Deserialize(AudioEffectsStorageCodec.ToLavalinkFilters(
                AudioEffectsStorageCodec.NormalizeDecibels(state.AudioEffectsJson)));
        return (state.VolumePercent is >= 0 and <= 200 ? state.VolumePercent.Value / 100f : null, filters);
    }

    /// <summary>
    /// Joins or resolves the voice player and waits for readiness within the caller&apos;s join deadline.
    /// </summary>
    /// <remarks>Cancellation bounds waiting, not the remote effects of an already-dispatched SDK join. Late completion remains observed and subject to cleanup.</remarks>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="channel">The discord channel? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<(ILavalinkPlayer? connection, IDiscordChannel? channel, ulong guildId, bool isValid)>
        TryJoinAndValidateAsync(IDiscordMessage message, IDiscordChannel? channel, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (channel is null || channel.Guild.Id == 0 || channel.Id == 0)
        {
            await responseBuilder.SendValidationErrorAsync(message,
                channel is null ? ValidationErrorKeys.UserNotInVoiceChannel : ValidationErrorKeys.LavalinkError,
                cancellationToken);
            return (null, channel, channel?.Guild.Id ?? 0, false);
        }

        var guildId = channel.Guild.Id;
        var operationId = Guid.NewGuid();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        deadline.CancelAfter(options.Value.JoinDeadline);
        try
        {
            await cleanupDisconnectedPlayerUseCase.ExecuteAsync(guildId, deadline.Token);
            // A failed startup recovery must block only this guild's join.

            if (!await recoverPlaybackUseCase.ExecuteAsync(guildId, deadline.Token))
            {
                logger.LogWarning(
                    "Join blocked by pending playback reconciliation. "
                    + "Guild={GuildId} Lifecycle={Lifecycle}",
                    guildId,
                    sessions.DescribeLifecycleState(guildId));

                await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.PlaybackBusy, cancellationToken);
                return (null, channel, guildId, false);
            }

            var existing = await _adapter.GetPlayerAsync(guildId, deadline.Token);

            if (existing is not null)
            {
                var captured = sessions.Capture(guildId, existing);

                if (captured is not null)
                {

                    if (existing.VoiceChannelId != channel.Id)
                    {
                        await responseBuilder.SendValidationErrorAsync(message, LocalizationKeys.PlaybackWrongVoiceChannel, deadline.Token);

                        return (null, channel, guildId, false);
                    }

                    if (await Connection.ValidateExistingAsync(sessions.ToCore(captured), deadline.Token))
                    {
                        sessions.RememberRecoveryChannels(captured, channel.Id, message.Channel.Id);
                        return (existing, channel, guildId, true);
                    }

                    var remote = await recovery.ProbeAsync(guildId, deadline.Token);
                    logger.LogInformation("Join validation. Guild={GuildId} Generation={Generation} " +
                        "Registered=true SdkConnected={SdkConnected} Remote={Remote} Reason=SdkValidationFailed",
                        guildId, captured.Generation, existing.ConnectionState.IsConnected, remote);
                    if (remote == RemotePlayerState.Missing)
                    {
                        ScheduleInvalidPlayerCleanup(captured, operationId);
                    }

                    await responseBuilder.SendValidationErrorAsync(message,
                        ValidationErrorKeys.BotIsNotConnectedError, deadline.Token);
                    return (null, channel, guildId, false);
                }

                // Do not adopt an unowned player. Quarantine + coordinated cleanup.
                _ = ObserveAsync(
                    sessions.CleanupUnownedPlayerAsync(guildId, existing,
                        player => playbackCleanupService.CleanupAsync(guildId, player, joinWasNeverInvoked: false)),
                    guildId, operationId);
                throw new PlaybackOperationBusyException("Unowned player cleanup is pending.");
            }

            var joined = await Connection.JoinAsync(guildId, channel.Id,
                task => _ = ObserveAsync(task, guildId, operationId), deadline.Token);
            var session = sessions.ResolvePlayerSession(joined) ?? throw new PlaybackSessionExpiredException();

            try
            {
                await sessions.MutateAsync(session, async () =>
                {
                    await playbackStateRepository.SetVolumePercentAsync(
                        guildId, (int)Math.Round(session.Player.Volume * 100f), deadline.Token);
                    await guildBotStatusRepository.UpsertConnectedVoiceAsync(guildId, channel.Id, channel.Name,
                        DiscordVoiceContextProvider.GetVoiceUserCount(channel), deadline.Token);
                    return true;
                });
            }
            catch (PlaybackSessionExpiredException)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                ScheduleInvalidPlayerCleanup(session, operationId);
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Voice status commit failed. OperationId={OperationId} Guild={GuildId}",
                    operationId, guildId);
            }

            if (!sessions.IsCurrent(session))
            {
                return (null, channel, guildId, false);
            }

            gatewayRecovery.Remember(sessions.ToCore(session), channel.Id);
            sessions.RememberRecoveryChannels(session, channel.Id, message.Channel.Id);
            return (session.Player, channel, guildId, true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PlaybackOperationBusyException exception)
        {
            logger.LogWarning(
                exception,
                "Join blocked by guild lifecycle ownership. "
                + "Guild={GuildId} Lifecycle={Lifecycle}",
                guildId,
                sessions.DescribeLifecycleState(guildId));

            await responseBuilder.SendValidationErrorAsync(
                message,
                ValidationErrorKeys.PlaybackBusy,
                cancellationToken);

            return (null, channel, guildId, false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Join failed. OperationId={OperationId} Guild={GuildId}", operationId, guildId);
            await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.LavalinkError,
                cancellationToken);
            return (null, channel, guildId, false);
        }
    }

    /// <summary>
    /// Resolves and validates the existing player without creating a voice connection.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="channel">The discord channel? dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<(ILavalinkPlayer? connection, IDiscordChannel? channel, ulong guildId, bool isValid)>
        TryGetAndValidateExistingPlayerAsync(
            IDiscordMessage message,
            IDiscordChannel? channel,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (channel is null)
        {
            await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.UserNotInVoiceChannel,
                cancellationToken);
            return (null, null, 0, false);
        }

        var guildId = channel.Guild.Id;
        var player = await _adapter.GetPlayerAsync(guildId, cancellationToken);
        var session = player is null ? null : sessions.Capture(guildId, player);

        if (session is not null && await Connection.ValidateExistingAsync(sessions.ToCore(session), cancellationToken))
        {
            return (player, channel, guildId, true);
        }

        await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.BotIsNotConnectedError,
            cancellationToken);
        return (null, channel, guildId, false);
    }

    /// <summary>
    /// Observes a late lifecycle task and logs failures after the original caller stops waiting.
    /// </summary>
    /// <param name="task">The task supplied for this operation.</param>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="operationId">The correlation identifier of the playback or command operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    private async Task ObserveAsync(Task task, ulong guildId, Guid operationId)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Late lifecycle operation failed. OperationId: {OperationId}, Guild: {GuildId}, Phase: {Phase}, Category: {Category}",
                operationId, guildId, "LateCompletion", "Lifecycle");
        }
    }

    /// <summary>
    /// Schedules cleanup of a rejected player through the lifecycle coordinator.
    /// </summary>
    /// <param name="session">The captured player generation whose ownership must remain current.</param>
    /// <param name="operationId">The correlation identifier of the playback or command operation.</param>
    private void ScheduleInvalidPlayerCleanup(PlaybackSession session, Guid operationId)
    {
        logger.LogWarning(
            "Invalid player cleanup requested. " + "Guild={GuildId} OperationId={OperationId} " +
            "ConnectionState={ConnectionState} PlayerState={PlayerState}", session.GuildId, operationId,
            session.Player.ConnectionState, session.Player.State);
        try
        {
            var cleanup = sessions.LeaveIfCurrentAsync(session,
                player => playbackCleanupService.CleanupAsync(session.GuildId, player, joinWasNeverInvoked: false));
            _ = ObserveAsync(cleanup, session.GuildId, operationId);
        }
        catch (PlaybackSessionExpiredException)
        {
            // A different lifecycle operation already superseded this session.
        }
    }
}
