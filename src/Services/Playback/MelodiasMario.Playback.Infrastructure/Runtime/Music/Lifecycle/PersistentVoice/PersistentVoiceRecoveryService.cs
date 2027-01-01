using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using DSharpPlus;
using Lavalink4NET;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.BotControl;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Controls;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Cleanup;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.PersistentVoice;

/// <summary>
/// Maintains persistent voice or active music connections and restores confirmed playback checkpoints.
/// </summary>
/// <remarks>
/// Periodic checkpoints approximate the last confirmed position. Missing channels, failed cleanup, and uncertain starts
/// defer recovery; no human listener is required. The application must explicitly run this worker and observe its lifetime.
/// </remarks>
/// <param name="discordClient">Provides available guilds and saved target channels.</param>
/// <param name="audioService">Provides registered Lavalink players.</param>
/// <param name="recoveryCache">Drops cached recovery state for removed guilds.</param>
/// <param name="recoverPersistentVoiceUseCase">Selects the current voice destination under the guild gate.</param>
/// <param name="playbackRepository">Reads and saves playback checkpoints.</param>
/// <param name="queueRepository">Validates queue ownership and pending starts.</param>
/// <param name="connectionService">Creates validated, owned voice players.</param>
/// <param name="trackPlaybackService">Restarts existing queue items under playback ownership.</param>
/// <param name="eventHandlers">Registers correlated playback events.</param>
/// <param name="recovery">Inspects and repairs remote Lavalink players.</param>
/// <param name="clock">Monotonic recovery time source.</param>
/// <param name="voiceRecovery">Resolves cache misses and pairs Discord voice events.</param>
/// <param name="interruptions">Measures observed media outages independently of repair.</param>
/// <param name="gateway">Invalidates observations on Discord READY.</param>
/// <param name="sessions">Coordinates player generations and cleanup.</param>
/// <param name="cleanupService">Confirms old player termination.</param>
/// <param name="options">Provides the configured join and cleanup deadlines for each recovery pass.</param>
/// <param name="musicControls">Maintains votes and empty-channel deadlines.</param>
/// <param name="playbackControls">Executes approved skips through the shared control path.</param>
/// <param name="logger">Records recovery failures and results.</param>
public sealed class PersistentVoiceRecoveryService(
    DiscordClient discordClient,
    IAudioService audioService,
    RecoverPersistentVoiceUseCase recoverPersistentVoiceUseCase,
    VoiceRecoveryCache recoveryCache,
    IPlaybackStateRepository playbackRepository,
    IQueueRepository queueRepository,
    IPlayerConnectionService connectionService,
    ITrackPlaybackService trackPlaybackService,
    IPlaybackEventHandlerService eventHandlers,
    PlayerRecovery recovery,
    TimeProvider clock,
    GatewaySessions gateway,
    DiscordVoiceRecovery voiceRecovery,
    PlaybackInterruptionMonitor interruptions,
    GuildPlaybackSessions sessions,
    LavalinkCleanupAdapter cleanupService,
    IOptions<PlaybackLifecycleOptions> options,
    ILogger<PersistentVoiceRecoveryService> logger,
    MusicControlSettingsService musicControls,
    IPlaybackControlService playbackControls)
{
    private const string PendingMutationReason = "PendingMutation";
    private const string CredentialsPhase = "Credentials";
    private const string NewerVoiceStateReason = "NewerVoiceState";
    private const string InspectionPhase = "Inspection";
    private const string SuccessOutcome = "success";
    private const string PlayerReuseMetric = "player_reuse";
    private const string PreCleanupPhase = "PreCleanup";
    private const string DiscordTargetUnconfirmedReason = "DiscordTargetUnconfirmed";
    private const string EvidenceChangedReason = "EvidenceChanged";
    private const string FailureOutcome = "failure";
    private const string FullRecoveryMetric = "full_recovery";
    private const string ReleaseOldVoicePhase = "ReleaseOldVoice";
    private const string RefreshVoiceOperation = "RefreshVoice";
    private const string PlayerRestoreMetric = "player_restore";
    private const string VoiceRepairMetric = "voice_repair";
    private const string RemoteConnectedReason = "RemoteConnected";
    private const string PersistentVoiceCheckpointOperation = "PersistentVoiceCheckpoint";
    private const string PersistentVoiceRestoreOperation = "PersistentVoiceRestore";
    private static readonly TimeSpan VoicePollInterval = TimeSpan.FromMilliseconds(150);

    private readonly ConcurrentDictionary<ulong, PlayerRecoveryWindow> _windows = new();
    private readonly ConcurrentDictionary<ulong, (long Generation, long Started)> _repairs = new();
    private readonly ConcurrentDictionary<ulong, (long Generation, long Connection)> _observed = new();
    private readonly ConcurrentDictionary<ulong, PositionCheckpoint> _saved = new();
    private readonly HashSet<ulong> _knownGuilds = [];
    private readonly ConcurrentDictionary<ulong, long> _restoreGeneration = new();

    /// <summary>One non-overlapping pass over current guilds for the shared worker.</summary>
    internal async Task MaintainAsync(CancellationToken cancellationToken)
    {
        var guilds = discordClient.Guilds.Keys.ToHashSet();

        foreach (var removed in _knownGuilds.Except(guilds).ToArray())
        {
            interruptions.Forget(removed);
            _repairs.TryRemove(removed, out _);
            _observed.TryRemove(removed, out _);
            _saved.TryRemove(removed, out _);
            _restoreGeneration.TryRemove(removed, out _);
            _windows.TryRemove(removed, out _);
            recoveryCache.Forget(removed);
            _knownGuilds.Remove(removed);
        }

        _knownGuilds.UnionWith(guilds);
        var jobs = guilds.Select(async guildId =>
        {
            try
            {
                using var maintenanceDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                maintenanceDeadline.CancelAfter(options.Value.JoinDeadline + options.Value.LeaveDeadline);
                await musicControls.MaintainAsync(guildId,
                    (message, member, attempt) => playbackControls.SkipVotedAttemptAsync(
                        message, member, attempt, maintenanceDeadline.Token),
                    maintenanceDeadline.Token);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Music control maintenance deferred. Guild={GuildId}", guildId);
            }

            if (!recovery.Online)
            {
                _windows.TryRemove(guildId, out _);
                logger.LogDebug("Recovery deferred. Guild={GuildId} Reason=NodeOffline", guildId);
                return;
            }

            await ReconcileSafelyAsync(guildId, cancellationToken);
        });

        await Task.WhenAll(jobs);
    }

    private async Task ReconcileSafelyAsync(ulong guildId, CancellationToken cancellationToken)
    {
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(options.Value.JoinDeadline + options.Value.LeaveDeadline);
            using var measurement = RecoveryMeasurementScope.ForGuild(guildId);

            await recoverPersistentVoiceUseCase.ExecuteAsync(
                guildId,
                async token =>
                {
                    var state = await playbackRepository.GetOrCreateAsync(guildId, token);
                    return (state.QueueItemId, state.IsRepeatingList);
                },
                (target, token) => ReconcileAsync(guildId, target, token),
                () => sessions.CaptureCurrent(guildId) is { } current && sessions.GetReadyAttemptId(current).HasValue,
                deadline.Token
            );
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _windows.TryRemove(guildId, out _);
            logger.LogWarning("Persistent voice recovery deferred. Guild={GuildId} Reason={Reason} Status={Status}",
                guildId, exception.GetType().Name, (exception as HttpRequestException)?.StatusCode);
        }
    }

    private async Task ReconcileAsync(ulong guildId, VoiceRecoveryDestination? target, CancellationToken cancellationToken)
    {
        if (target is null)
        {
            interruptions.Forget(guildId);
            _repairs.TryRemove(guildId, out _);
            _observed.TryRemove(guildId, out _);
            _windows.TryRemove(guildId, out _);
            _restoreGeneration.TryRemove(guildId, out _);
            return;
        }

        var (voiceChannelId, textChannelId, persistent) = target;
        if (!discordClient.Guilds.TryGetValue(guildId, out var guild)
            || guild.IsUnavailable)
        {
            _windows.TryRemove(guildId, out _);
            logger.LogInformation("Recovery deferred. Guild={GuildId} Reason=DiscordGuildUnavailable", guildId);
            return;
        }

        var voice = guild.Channels.GetValueOrDefault(voiceChannelId)
            ?? await guild.GetChannelAsync(voiceChannelId)
            .WaitAsync(cancellationToken);

        var text = guild.Channels.GetValueOrDefault(textChannelId)
            ?? await guild.GetChannelAsync(textChannelId)
            .WaitAsync(cancellationToken);

        if (voice.GuildId != guildId || text.GuildId != guildId)
        {
            throw new InvalidOperationException(
                "Persistent voice targets belong to a different guild.");
        }

        IDiscordChannel voiceChannel = new DiscordChannelWrapper(voice, guild: guild);
        IDiscordChannel textChannel = new DiscordChannelWrapper(text, guild: guild);

        var epoch = gateway.Epoch;
        var registered = await audioService.Players.GetPlayerAsync(guildId, cancellationToken);
        var session = sessions.CaptureCurrent(guildId);
        if (registered is not null && !ReferenceEquals(registered, session?.Player))
        {
            _windows.TryRemove(guildId, out _);
            logger.LogWarning("Recovery deferred. Guild={GuildId} Reason=ForeignRegistration Registered=true", guildId);
            return;
        }

        var botId = discordClient.CurrentUser.Id;
        VoiceObservation ObserveDiscord() => VoiceObservation.FromCache(guild, botId);

        var cached = ObserveDiscord();
        var scope = new RecoveryScope(session?.Generation, recovery.ConnectionNumber, epoch, voiceChannelId);
        var window = _windows.GetOrAdd(guildId, _ => new PlayerRecoveryWindow(clock));
        var started = Stopwatch.GetTimestamp();

        var discord = await voiceRecovery.ResolveAsync(guild, botId, cached, voiceChannelId, cancellationToken);

        bool OwnsPlayer() =>
            gateway.Epoch == epoch && recovery.Online && recovery.ConnectionNumber == scope.Connection &&
            discordClient.Guilds.TryGetValue(guildId, out var latest) && ReferenceEquals(latest, guild) &&
            !guild.IsUnavailable &&
            ReferenceEquals(registered, audioService.Players.TryGetPlayer(guildId, out var current) ? current : null) &&
            (session is null ? sessions.CaptureCurrent(guildId) is null : sessions.IsCurrent(session));

        bool StillCurrent() => OwnsPlayer() && cached.Unchanged(ObserveDiscord());

        void StartRepair()
        {
            if (session is not null)
            {
                var current = (session.Generation, Stopwatch.GetTimestamp());
                _repairs.AddOrUpdate(guildId, current, (_, old) => old.Generation == session.Generation ? old : current);
            }
        }

        Task<RecoveryDecision> InspectAsync(RecoveryVoice? fresh = null) =>
            recovery.CheckAsync(guildId, session, scope, window, discord, registered is not null,
                cancellationToken,
                session is null ? null : attempt => eventHandlers.ReconcileIdle(guildId, session.Player, attempt),
                StartRepair, StillCurrent, fresh);

        RecoveryDecision outcome;
        try
        {
            outcome = await InspectAsync();
            if (session is not null && outcome.Evidence.Remote is RemotePlayerState.Disconnected or RemotePlayerState.Missing)
            {
                interruptions.Disconnected(session);
            }

            if (session is not null && outcome.Action == Repair.RefreshVoice)
            {
                var attempt = sessions.GetReadyAttemptId(session);
                if (sessions.HasPendingFilterChange(session) ||
                    (await queueRepository.GetPendingStartsAsync(guildId, cancellationToken)).Count != 0)
                {
                    LogDecision(guildId, scope, outcome with
                    {
                        Action = Repair.Waiting,
                        Reason = PendingMutationReason
                    }, CredentialsPhase);
                    return;
                }

                bool UnchangedOwner() => OwnsPlayer() && sessions.GetReadyAttemptId(session) == attempt;
                LogDecision(guildId, scope, outcome, CredentialsPhase);
                StartRepair();
                var fresh = await RequestVoiceAsync(session, botId, scope,
                    () => StillCurrent() && UnchangedOwner(), cancellationToken);
                if (!UnchangedOwner())
                {
                    throw new PlaybackSessionExpiredException();
                }

                window.RecordRefresh(fresh is not null);
                if (fresh is null)
                {
                    return;
                }

                var after = ObserveDiscord();
                if (!cached.Unchanged(after) && (after.ChannelId != voiceChannelId ||
                    (after.Complete && after.SessionId != fresh.SessionId)))
                {
                    window.Reset();
                    LogDecision(guildId, scope, outcome with
                    {
                        Action = Repair.Waiting,
                        Reason = NewerVoiceStateReason
                    }, CredentialsPhase);
                    return;
                }

                cached = after;
                discord = new VoiceObservation(voiceChannelId, fresh.SessionId);
                // Re-read Lavalink under a new reservation. The SDK may already have repaired it.
                outcome = await InspectAsync(fresh);
            }
        }
        catch (Exception exception) when (exception is PlaybackSessionExpiredException or PlaybackOperationBusyException)
        {
            logger.LogInformation("Recovery deferred. Guild={GuildId} Generation={Generation} Reason={Reason}",
                guildId, scope.Generation, exception.GetType().Name);
            throw;
        }

        LogDecision(guildId, scope, outcome, InspectionPhase);
        var repaired = outcome.Evidence is { Remote: RemotePlayerState.Connected, DiscordChannelMatch: not false, RemoteChannelMatch: not false } &&
            FinishRepair(guildId, scope, SuccessOutcome);
        if (outcome.Action == Repair.Healthy && session is not null)
        {
            if (!repaired && (!_observed.TryGetValue(guildId, out var last) ||
                last.Generation != session.Generation || last.Connection != recovery.ConnectionNumber))
            {
                RecoveryMetrics.Record(PlayerReuseMetric, SuccessOutcome, started);
            }

            _observed[guildId] = (session.Generation, recovery.ConnectionNumber);
            _windows.TryRemove(guildId, out _);

            if ((!persistent && session.Player.CurrentTrack is null)
                || (_restoreGeneration.TryGetValue(guildId, out var generation) && generation == session.Generation))
            {
                await RestoreAsync(session, textChannel, cancellationToken);
            }

            await SaveCheckpointAsync(session, cancellationToken);
            return;
        }

        if (outcome.Action != Repair.Rejoin)
        {
            _observed.TryRemove(guildId, out _);
            return;
        }

        // Do not carry an old loss verdict across a pending start or any change of ownership.
        var attemptId = session is null ? null : sessions.GetReadyAttemptId(session);
        var pending = await queueRepository.GetPendingStartsAsync(guildId, cancellationToken);
        if (pending.Count != 0 || (session is not null && sessions.HasPendingFilterChange(session)))
        {
            window.Reset();
            LogDecision(guildId, scope, outcome with
            {
                Action = Repair.Waiting,
                Reason = PendingMutationReason
            }, PreCleanupPhase);
            return;
        }

        var latestPlayer = await audioService.Players.GetPlayerAsync(guildId, cancellationToken);
        var confirmation = session is null ? discord :
            await voiceRecovery.ResolveAsync(guild, botId, cached, voiceChannelId, cancellationToken, force: true);
        if (session is not null && (confirmation.ChannelId is null ||
            (confirmation.ChannelId != 0 && confirmation.ChannelId != voiceChannelId)))
        {
            window.Reset();
            LogDecision(guildId, scope, outcome with
            {
                Action = Repair.Waiting,
                Reason = DiscordTargetUnconfirmedReason
            }, PreCleanupPhase);
            return;
        }

        var confirmed = await recovery.ConfirmAsync(guildId, scope, confirmation, session?.Player,
            latestPlayer is not null, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (confirmed != outcome.Evidence || !ReferenceEquals(registered, latestPlayer) ||
            !StillCurrent() || (session is not null && sessions.GetReadyAttemptId(session) != attemptId))
        {
            window.Reset();
            LogDecision(guildId, scope, new(Repair.Waiting, EvidenceChangedReason, confirmed), PreCleanupPhase);
            return;
        }

        LogDecision(guildId, scope, outcome, PreCleanupPhase);
        window.Reset();
        FinishRepair(guildId, scope, FailureOutcome);

        using var full = new RecoveryMetrics.Stage(FullRecoveryMetric, Stopwatch.GetTimestamp());

        if (session is not null)
        {
            var cleanupTask = sessions.LeaveIfCurrentAsync(session, player => cleanupService.CleanupAsync(guildId, player, joinWasNeverInvoked: false, recovery: true));

            _ = ObserveCleanupAsync(cleanupTask, guildId);
            var cleanup = await cleanupTask.WaitAsync(cancellationToken);

            if (!cleanup.FullySucceeded)
            {
                throw new InvalidOperationException("Old player cleanup has not fully settled.");
            }
        }
        else
        {
            var retry = sessions.RetryClosingCleanup(guildId, player => cleanupService.CleanupAsync(guildId, player, joinWasNeverInvoked: false, recovery: true));

            if (retry is not null)
            {
                _ = ObserveCleanupAsync(retry, guildId);
                var cleanup = await retry.WaitAsync(cancellationToken);

                if (!cleanup.FullySucceeded)
                {
                    throw new InvalidOperationException("Quarantined cleanup has not fully settled.");
                }
            }
        }

        if (!recovery.Online || recovery.ConnectionNumber != scope.Connection
            || gateway.Epoch != epoch)
        {
            logger.LogWarning("Recovery deferred after cleanup. Guild={GuildId} Reason=ConnectionChanged", guildId);
            return;
        }

        var remainingChannel = ObserveDiscord().ChannelId;
        if (remainingChannel is > 0 && remainingChannel != voiceChannelId)
        {
            logger.LogWarning("Recovery deferred after cleanup. Guild={GuildId} Reason=DiscordChannelChanged", guildId);
            return;
        }

        if (session is not null && remainingChannel == voiceChannelId)
        {
            LogDecision(guildId, scope, outcome, ReleaseOldVoicePhase);
            await audioService.DiscordClient.SendVoiceUpdateAsync(guildId, null, true, false, cancellationToken);

            while (guild.VoiceStates.TryGetValue(discordClient.CurrentUser.Id, out var currentVoiceState) && currentVoiceState.ChannelId is > 0)
            {
                await Task.Delay(VoicePollInterval, cancellationToken);
            }
        }

        if (!recovery.Online || recovery.ConnectionNumber != scope.Connection || gateway.Epoch != epoch ||
            sessions.CaptureCurrent(guildId) is not null || audioService.Players.HasPlayer(guildId) ||
            (ObserveDiscord().ChannelId is > 0 and var activeChannel && activeChannel != voiceChannelId))
        {
            logger.LogWarning("Recovery deferred before join. Guild={GuildId} Reason=OwnershipOrConnectionChanged", guildId);
            return;
        }

        var message = new BotControlDiscordMessage(textChannel, new DiscordUserWrapper(discordClient.CurrentUser));

        var joined = await connectionService.TryJoinAndValidateAsync(message, voiceChannel, cancellationToken);

        if (!joined.isValid || joined.connection is null)
        {
            throw new InvalidOperationException("Persistent voice join did not produce a valid player.");
        }

        var restoredSession = sessions.Capture(guildId, joined.connection)
            ?? throw new PlaybackSessionExpiredException();

        _restoreGeneration[guildId] = restoredSession.Generation;

        eventHandlers.RegisterPlaybackFinishedHandler(guildId, joined.connection, textChannel);

        await RestoreAsync(restoredSession, textChannel, cancellationToken);
        _observed[guildId] = (restoredSession.Generation, recovery.ConnectionNumber);
        full.Complete();

        _windows.TryRemove(guildId, out _);

        logger.LogInformation("Voice restored for persistent mode or remaining music. Guild={GuildId} Channel={ChannelId}", guildId, voiceChannelId);
    }

    private async Task<RecoveryVoice?> RequestVoiceAsync(PlaybackSession session, ulong botId, RecoveryScope scope,
        Func<bool> current, CancellationToken token)
    {
        var reservation = await sessions.ReserveControlAsync(session, RefreshVoiceOperation, token);
        var released = false;
        try
        {
            return await voiceRecovery.RequestAsync(session.GuildId, botId, scope, async deadline =>
            {
                await sessions.RunTransportAsync(session, async () =>
                {
                    sessions.ValidateControl(session, reservation);
                    if (!current() || session.Player.VoiceChannelId != scope.Channel)
                    {
                        throw new PlaybackSessionExpiredException();
                    }

                    await audioService.DiscordClient.SendVoiceUpdateAsync(session.GuildId, scope.Channel, false, false, deadline);
                    return true;
                });

                // Discord event delivery can take seconds. Do not retain the player reservation.
                sessions.ReleaseControl(reservation);
                released = true;
            }, token);
        }
        finally
        {
            if (!released)
            {
                sessions.ReleaseControl(reservation);
            }
        }
    }

    private bool FinishRepair(ulong guildId, RecoveryScope scope, string outcome)
    {
        if (!_repairs.TryRemove(guildId, out var repair) || repair.Generation != scope.Generation)
        {
            return false;
        }

        RecoveryMetrics.Record(PlayerRestoreMetric, outcome, repair.Started);
        RecoveryMetrics.Record(VoiceRepairMetric, outcome, repair.Started);
        logger.LogInformation("Voice repair completed. Guild={GuildId} Generation={Generation} Outcome={Outcome} DurationMs={DurationMs}",
            guildId, scope.Generation, outcome, Stopwatch.GetElapsedTime(repair.Started).TotalMilliseconds);
        return true;
    }

    private void LogDecision(ulong guildId, RecoveryScope scope, RecoveryDecision decision, string phase)
    {
        var state = decision.Evidence;
        var level = decision.Action switch
        {
            Repair.Healthy when _observed.TryGetValue(guildId, out var last) &&
                last.Generation == scope.Generation && last.Connection == scope.Connection &&
                decision.Reason == RemoteConnectedReason => LogLevel.Debug,
            Repair.Rejoin => LogLevel.Warning,
            _ => LogLevel.Information
        };

        logger.Log(level,
            "Voice recovery. Guild={GuildId} Generation={Generation} Connection={Connection} GatewayEpoch={GatewayEpoch} " +
            "Target={Target} Phase={Phase} Decision={Decision} Reason={Reason} Registered={Registered} " +
            "SdkConnected={SdkConnected} Remote={Remote} SdkChannelMatch={SdkChannelMatch} " +
            "DiscordChannelMatch={DiscordChannelMatch} RemoteChannelMatch={RemoteChannelMatch} " +
            "DiscordSessionMatch={DiscordSessionMatch} RemoteSessionMatch={RemoteSessionMatch} " +
            "DiscordRemoteSessionMatch={DiscordRemoteSessionMatch} CredentialsComplete={CredentialsComplete} DiscordAbsent={DiscordAbsent}",
            guildId, scope.Generation, scope.Connection, scope.Gateway, scope.Channel, phase, decision.Action,
            decision.Reason, state.Registered, state.SdkConnected, state.Remote, state.SdkChannelMatch,
            state.DiscordChannelMatch, state.RemoteChannelMatch, state.DiscordSessionMatch, state.RemoteSessionMatch,
            state.DiscordRemoteSessionMatch, state.CredentialsComplete, state.DiscordAbsent);
    }

    /// <summary>
    /// Saves position only for the ready track protected by the current control reservation.
    /// </summary>
    /// <param name="session">The current player generation with a confirmed track attempt.</param>
    /// <param name="cancellationToken">Cancels supported checkpoint persistence.</param>
    /// <returns>A task completing after a matching queue item is checkpointed or no eligible attempt remains.</returns>
    private async Task SaveCheckpointAsync(PlaybackSession session, CancellationToken cancellationToken)
    {
        var reservation = sessions.ReserveControl(session, PersistentVoiceCheckpointOperation);

        try
        {
            var queueItemId = sessions.GetReadyQueueItemId(session);

            if (!queueItemId.HasValue || sessions.GetReadyAttemptId(session) is not { } attempt)
            {
                return;
            }

            await sessions.MutateAsync(session, async () =>
            {
                sessions.ValidateControl(session, reservation);

                if (session.Player.Position is not { } last)
                {
                    return false;
                }

                var position = last.Position;

                if (position < TimeSpan.Zero)
                {
                    position = TimeSpan.Zero;
                }

                var duration = session.Player.CurrentTrack?.Duration;

                if (duration is { } length && length > TimeSpan.Zero && position > length)
                {
                    position = length;
                }

                var paused = session.Player.State == PlayerState.Paused;

                var sample = new PositionCheckpoint(session.Generation, attempt, (int)position.TotalSeconds,
                    paused, TimeProvider.System.GetTimestamp());

                if (_saved.TryGetValue(session.GuildId, out var previous)
                    && !sample.IsDirty(previous))
                {
                    return true;
                }

                var state = await playbackRepository.GetOrCreateAsync(session.GuildId, cancellationToken);
                sessions.ValidateControl(session, reservation);

                if (state.QueueItemId != queueItemId || sessions.GetReadyAttemptId(session) != attempt)
                {
                    return false;
                }

                if (state.IsPaused != paused || state.PositionSeconds != sample.Seconds)
                {
                    await playbackRepository.SetPlaybackPositionAsync(session.GuildId, position, paused, cancellationToken);
                }

                sessions.ValidateControl(session, reservation);
                _saved[session.GuildId] = sample;
                return true;
            });
        }
        finally
        {
            sessions.ReleaseControl(reservation);
        }
    }

    /// <summary>
    /// Restores a confirmed playing occurrence, or starts waiting music when no eligible checkpoint remains.
    /// </summary>
    /// <param name="session">The replacement player generation receiving the retained queue item.</param>
    /// <param name="textChannel">The saved channel used for subsequent playback events and notifications.</param>
    /// <param name="cancellationToken">Bounds supported checkpoint reads and owned start operations.</param>
    /// <returns>A task completing after confirmed restoration or an idle connection with no eligible checkpoint.</returns>
    /// <remarks>Unknown starts are not blindly replayed. Non-seekable tracks restart without a position.</remarks>
    private async Task RestoreAsync(
        PlaybackSession session,
        IDiscordChannel textChannel,
        CancellationToken cancellationToken)
    {
        var reservation = sessions.ReserveControl(
            session,
            PersistentVoiceRestoreOperation);

        try
        {
            if (session.Player.CurrentTrack is not null)
            {
                _restoreGeneration.TryRemove(session.GuildId, out _);
                return;
            }

            var state = await playbackRepository.GetOrCreateAsync(
                session.GuildId,
                cancellationToken);

            if (state.QueueItemId is not { } queueItemId)
            {
                await RestoreQueuedAsync(session, textChannel, reservation, cancellationToken);
                return;
            }

            var item = await queueRepository.GetByIdAsync(
                queueItemId,
                cancellationToken);

            if (item is null
                || item.GuildId != session.GuildId
                || item.State != QueueItemState.Playing)
            {
                await RestoreQueuedAsync(session, textChannel, reservation, cancellationToken);
                return;
            }

            var track = Lavalink4NET.Tracks.LavalinkTrack.Parse(
                item.TrackIdentifier,
                CultureInfo.InvariantCulture);

            var position = track.IsSeekable
                ? TimeSpan.FromSeconds(Math.Max(0, state.PositionSeconds))
                : TimeSpan.Zero;

            if (track.Duration > TimeSpan.Zero
                && position >= track.Duration)
            {
                position = TimeSpan.FromMilliseconds(
                    Math.Max(0, track.Duration.TotalMilliseconds - 1));
            }

            var result = await trackPlaybackService.StartExistingAsync(
                session,
                textChannel,
                queueItemId,
                PlaybackStartReason.Recovery,
                reservation: reservation,
                cancellationToken: cancellationToken,
                resume: new PlaybackResumeOptions(
                    position,
                    state.IsPaused));

            if (result.Status == PlaybackStartStatus.Started)
            {
                _restoreGeneration.TryRemove(session.GuildId, out _);
                return;
            }

            throw new PlaybackOperationBusyException(
                $"Playback restoration requires reconciliation: {result.Status}.");
        }
        finally
        {
            sessions.ReleaseControl(reservation);
        }
    }

    /// <summary>
    /// Starts waiting music when no confirmed playing checkpoint remains, without retrying uncertain dispatch.
    /// </summary>
    /// <param name="session">The owned replacement or idle player generation.</param>
    /// <param name="textChannel">The remembered playback notification channel.</param>
    /// <param name="reservation">The exclusive restore reservation held by the caller.</param>
    /// <param name="cancellationToken">Cancels supported queue and transport operations.</param>
    /// <returns>A task completing after a confirmed start or an empty queue.</returns>
    private async Task RestoreQueuedAsync(
        PlaybackSession session,
        IDiscordChannel textChannel,
        ControlReservation reservation,
        CancellationToken cancellationToken)
    {
        var result = await trackPlaybackService.TryPlayNextTrackAsync(
            session,
            textChannel,
            PlaybackStartReason.Recovery,
            reservation,
            cancellationToken);

        if (result.Status == PlaybackStartStatus.Empty
            && await sessions.MutateAsync(session,
                () => queueRepository.RestartActiveBatchAsync(session.GuildId, cancellationToken)))
        {
            result = await trackPlaybackService.TryPlayNextTrackAsync(
                session,
                textChannel,
                PlaybackStartReason.Recovery,
                reservation,
                cancellationToken);
        }

        if (result.Status is PlaybackStartStatus.Started or PlaybackStartStatus.Empty)
        {
            _restoreGeneration.TryRemove(session.GuildId, out _);
            return;
        }

        throw new PlaybackOperationBusyException($"Queued playback restoration requires reconciliation: {result.Status}.");
    }

    /// <summary>
    /// Observes owned cleanup after a recovery caller has stopped waiting.
    /// </summary>
    /// <param name="cleanup">The lifecycle-owned task that must finish independently of caller cancellation.</param>
    /// <param name="guildId">The guild included in late-failure diagnostics.</param>
    /// <returns>A task completing after the late cleanup outcome has been observed.</returns>
    private async Task ObserveCleanupAsync(Task<LeaveResult> cleanup, ulong guildId)
    {
        try
        {
            await cleanup.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Persistent voice cleanup failed after admission. Guild={GuildId}", guildId);
        }
    }
}
