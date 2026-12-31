using System.Collections.Concurrent;
using System.Diagnostics;
using DSharpPlus;
using Lavalink4NET;
using Lavalink4NET.Players;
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
/// <param name="recoverPersistentVoiceUseCase">Selects the current voice destination under the guild gate.</param>
/// <param name="playbackRepository">Reads and saves playback checkpoints.</param>
/// <param name="queueRepository">Validates queue ownership and pending starts.</param>
/// <param name="connectionService">Creates validated, owned voice players.</param>
/// <param name="trackPlaybackService">Restarts existing queue items under playback ownership.</param>
/// <param name="eventHandlers">Registers correlated playback events.</param>
/// <param name="recovery">Inspects and repairs remote Lavalink players.</param>
/// <param name="sessions">Coordinates player generations and cleanup.</param>
/// <param name="cleanupService">Confirms old player termination.</param>
/// <param name="options">Provides the configured join and cleanup deadlines for each recovery pass.</param>
/// <param name="musicControls">Maintains votes and empty-channel deadlines.</param>
/// <param name="playbackControls">Executes approved skips through the shared control path.</param>
/// <param name="logger">Records recovery failures and results.</param>
public sealed class  PersistentVoiceRecoveryService(
    DiscordClient discordClient,
    IAudioService audioService,
    RecoverPersistentVoiceUseCase recoverPersistentVoiceUseCase,
    IPlaybackStateRepository playbackRepository,
    IQueueRepository queueRepository,
    IPlayerConnectionService connectionService,
    ITrackPlaybackService trackPlaybackService,
    IPlaybackEventHandlerService eventHandlers,
    PlayerRecovery recovery,
    GuildPlaybackSessions sessions,
    LavalinkCleanupAdapter cleanupService,
    IOptions<PlaybackLifecycleOptions> options,
    ILogger<PersistentVoiceRecoveryService> logger,
    MusicControlSettingsService musicControls,
    IPlaybackControlService playbackControls)
{
    private readonly ConcurrentDictionary<ulong, DateTimeOffset> _disconnectedSince = new();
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
            _repairs.TryRemove(removed, out _);
            _observed.TryRemove(removed, out _);
            _saved.TryRemove(removed, out _);
            _restoreGeneration.TryRemove(removed, out _);
            _disconnectedSince.TryRemove(removed, out _);
            recoverPersistentVoiceUseCase.Forget(removed);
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
            using var measurement = RecoveryDbMetrics.ForGuild(guildId);

            await recoverPersistentVoiceUseCase.ExecuteAsync(guildId, async token =>
            {
                var state = await playbackRepository.GetOrCreateAsync(guildId, token);
                return (state.QueueItemId, state.IsRepeatingList);
            }, (target, token) => ReconcileAsync(guildId, target, token), deadline.Token,
                () => sessions.CaptureCurrent(guildId) is { } current && sessions.GetReadyAttemptId(current).HasValue);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Persistent voice recovery deferred. Guild={GuildId}", guildId);
        }
    }

    private async Task ReconcileAsync(ulong guildId, VoiceRecoveryDestination? target, CancellationToken cancellationToken)
    {
        if (target is null)
        {
            _repairs.TryRemove(guildId, out _);
            _observed.TryRemove(guildId, out _);
            _disconnectedSince.TryRemove(guildId, out _);
            _restoreGeneration.TryRemove(guildId, out _);
            return;
        }

        var (voiceChannelId, textChannelId, persistent) = target;
        if (!discordClient.Guilds.TryGetValue(guildId, out var guild))
        {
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

        var registered = await audioService.Players.GetPlayerAsync(guildId, cancellationToken);

        var session = sessions.CaptureCurrent(guildId);

        if (registered is not null && !ReferenceEquals(registered, session?.Player))
        {
            return;
        }

        if (session is not null && ReferenceEquals(registered, session.Player))
        {
            var elapsed = _disconnectedSince.TryGetValue(guildId, out var since) && DateTimeOffset.UtcNow - since >= TimeSpan.FromSeconds(10);
            var started = Stopwatch.GetTimestamp();
            var outcome = await recovery.CheckAsync(session, voiceChannelId, elapsed, cancellationToken,
                attempt => eventHandlers.ReconcileIdle(guildId, session.Player, attempt),
                () => _repairs.TryAdd(guildId, (session.Generation, started)));

            switch (outcome)
            {
                case Repair.Healthy:
                    if (_repairs.TryRemove(guildId, out var repair) && repair.Generation == session.Generation)
                    {
                        RecoveryMetrics.Record("player_restore", "success", repair.Started);
                    }
                    else if (!_observed.TryGetValue(guildId, out var last) ||
                        last.Generation != session.Generation || last.Connection != recovery.ConnectionNumber)
                    {
                        RecoveryMetrics.Record("player_reuse", "success", started);
                    }

                    _observed[guildId] = (session.Generation, recovery.ConnectionNumber);
                    _disconnectedSince.TryRemove(guildId, out _);

                    if ((!persistent && session.Player.CurrentTrack is null) || (_restoreGeneration.TryGetValue(guildId, out var generation) && generation == session.Generation))
                    {
                        await RestoreAsync(session, textChannel, cancellationToken);
                    }

                    await SaveCheckpointAsync(session, cancellationToken);
                    return;

                case Repair.Waiting:
                    _disconnectedSince.TryAdd(guildId, DateTimeOffset.UtcNow);
                    return;

                case Repair.Rejoin:
                    var firstFailure = _disconnectedSince.GetOrAdd(guildId, DateTimeOffset.UtcNow);

                    if (DateTimeOffset.UtcNow - firstFailure < TimeSpan.FromSeconds(10))
                    {
                        return;
                    }

                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(outcome));
            }
        }

        if (!recovery.Online)
        {
            return;
        }

        if (_repairs.TryRemove(guildId, out var abandoned))
        {
            RecoveryMetrics.Record("player_restore", "failure", abandoned.Started);
        }

        using var full = new RecoveryMetrics.Stage("full_recovery", Stopwatch.GetTimestamp());

        // A pending start is not permission to blindly replay its track.
        var pending = await queueRepository.GetPendingStartsAsync(guildId, cancellationToken);

        if (pending.Count != 0)
        {
            throw new PlaybackOperationBusyException("Pending playback must reconcile before persistent voice recovery.");
        }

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

        if (!recovery.Online)
        {
            return;
        }

        if (session is not null && guild.VoiceStates.TryGetValue(discordClient.CurrentUser.Id, out var voiceState) && voiceState.ChannelId is > 0)
        {
            await audioService.DiscordClient.SendVoiceUpdateAsync(guildId, null, true, false, cancellationToken);

            while (guild.VoiceStates.TryGetValue(discordClient.CurrentUser.Id, out var currentVoiceState) && currentVoiceState.ChannelId is > 0)
            {
                await Task.Delay(150, cancellationToken);
            }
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

        _disconnectedSince.TryRemove(guildId, out _);

        logger.LogInformation("Voice restored for persistent mode or remaining music. Guild={GuildId} Channel={ChannelId}", guildId, voiceChannelId);
    }

    /// <summary>
    /// Saves position only for the ready track protected by the current control reservation.
    /// </summary>
    /// <param name="session">The current player generation with a confirmed track attempt.</param>
    /// <param name="cancellationToken">Cancels supported checkpoint persistence.</param>
    /// <returns>A task completing after a matching queue item is checkpointed or no eligible attempt remains.</returns>
    private async Task SaveCheckpointAsync(PlaybackSession session, CancellationToken cancellationToken)
    {
        var reservation = sessions.ReserveControl(session, "PersistentVoiceCheckpoint");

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

                if (_saved.TryGetValue(session.GuildId, out var previous) && !sample.IsDirty(previous))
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
            "PersistentVoiceRestore");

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
                null);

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
