using Lavalink4NET;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Realtime;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Cleanup;

/// <summary>
/// Runs bounded cleanup phases and reports local, remote, and persistence outcomes separately.
/// </summary>
/// <remarks>Cleanup owns independent phase deadlines. Caller cancellation must not abandon an uncertain remote player or incorrectly persist a confirmed disconnect. FullySucceeded requires local invalidation and the applicable timer, subscription, disconnect, and persistence phases to settle successfully; Stop is reported separately.</remarks>
/// <param name="audioService">The audio service dependency used by this boundary.</param>
/// <param name="eventHandlers">The playback event handler service dependency used by this boundary.</param>
/// <param name="cleanup">Validates remote evidence and settles the durable checkpoint.</param>
/// <param name="playbackStateRepository">The playback state repository dependency used by this boundary.</param>
/// <param name="guildBotStatusRepository">The guild bot status repository dependency used by this boundary.</param>
/// <param name="options">The configured typed options consumed by this boundary.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
public sealed class LavalinkCleanupAdapter(
    IAudioService audioService,
    IPlaybackEventHandlerService eventHandlers,
    PlaybackCleanupService cleanup,
    IPlaybackStateRepository playbackStateRepository,
    IGuildBotStatusRepository guildBotStatusRepository,
    IOptions<PlaybackLifecycleOptions> options,
    ILogger<LavalinkCleanupAdapter> logger)
{
    // Only invoke as a GuildPlaybackSessions.LeaveAsync cleanup callback.
    // LeaveAsync has already invalidated and drained the old generation.

    /// <summary>
    /// Runs cleanup phases and returns their separate outcomes instead of treating partial cleanup as success.
    /// </summary>
    /// <remarks>
    /// Invoke through leave after invalidating ownership and draining transports. Unknown remote effects remain fenced.
    /// Persistent voice or remembered music recovery retains the checkpoint; explicit leave cancels both first.
    /// </remarks>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="player">The lavalink player? dependency used by this boundary.</param>
    /// <param name="joinWasNeverInvoked">Whether the SDK join was never called, proving this attempt created no remote player.</param>
    /// <param name="recovery">Whether the cleanup is part of a recovery process.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<LeaveResult> CleanupAsync(ulong guildId, ILavalinkPlayer? player, bool joinWasNeverInvoked, bool recovery)
    {
        var subscription = await PhaseAsync(guildId, "Subscription", async _ => await eventHandlers.CleanupGuildAsync(guildId));
        var stop = LeavePhaseState.NotApplicable;
        var remote = LeavePhaseState.Unknown;
        var audioEffects = recovery
            ? LeavePhaseState.NotApplicable
            : await PhaseAsync(guildId, "AudioEffectsPersistence", ct => playbackStateRepository.SetAudioEffectsAsync(guildId, null, ct));

        if (player is null)
        {
            await PhaseAsync(guildId, "ResolvePlayer", async ct => player = await audioService.Players.GetPlayerAsync(guildId, ct));
        }

        var disconnectedSessionId = player?.SessionId;

        if (player is not null)
        {
            logger.LogWarning("Starting playback cleanup. Guild={GuildId} Recovery={Recovery} " +
                "SdkConnected={SdkConnected} Channel={ChannelId} PlayerState={PlayerState}",
                guildId, recovery, player.ConnectionState.IsConnected, player.VoiceChannelId, player.State);
            stop = await PhaseAsync(guildId, "Stop", async ct => await player.StopAsync(ct));
            // Stop failure must not skip the disconnect attempt.
            remote = await PhaseAsync(guildId, "Disconnect", async ct =>
            {
                logger.LogWarning("Bot requests voice disconnect during cleanup. Guild={GuildId} Recovery={Recovery} Stop={Stop}",
                    guildId, recovery, stop);
                await player.DisconnectAsync(ct);
            });

            if (player.SessionId != disconnectedSessionId)
            {
                remote = LeavePhaseState.Unknown;
            }
        }
        else if (joinWasNeverInvoked)
        {
            // Evidence is SDK join was never called, not registry absence.
            remote = LeavePhaseState.NotApplicable;
        }

        // A missing managed player does not prove absence. A dead, durably
        // identified old node session can provide that proof instead.

        if (
            remote is
            not (LeavePhaseState.Succeeded or LeavePhaseState.NotApplicable))
        {
            await PhaseAsync(guildId, "RemoteSessionEvidence", async ct =>
            {
                if (await cleanup.IsGoneAsync(guildId, disconnectedSessionId, ct))
                {
                    remote = LeavePhaseState.Succeeded;
                }
            });
        }

        var voice = LeavePhaseState.NotAttempted;
        var current = LeavePhaseState.NotAttempted;

        if (remote is LeavePhaseState.Succeeded or LeavePhaseState.NotApplicable)
        {
            voice = await PhaseAsync(guildId, "VoicePersistence", ct => guildBotStatusRepository.MarkDisconnectedVoiceAsync(guildId, ct));
            current = await PhaseAsync(guildId, "CurrentAndPendingPersistence", async ct =>
            {
                var confirmedSession = player?.SessionId == disconnectedSessionId ? disconnectedSessionId : null;
                if (!recovery && await cleanup.SettleAndShouldClearAsync(guildId, remote, confirmedSession,
                    async token => (await playbackStateRepository.GetOrCreateAsync(guildId, token)).QueueItemId, ct))
                {
                    await playbackStateRepository.SetCurrentTrackAsync(guildId, null, null, PlaybackEventNames.PlaybackStopped, ct);
                }

            });
        }

        var result = new LeaveResult(LeavePhaseState.Succeeded, LeavePhaseState.NotApplicable, subscription, stop, remote, voice, current, audioEffects);
        logger.LogInformation("Playback cleanup finished. Guild={GuildId} Result={@Result}", guildId, result);
        return result;
    }


    public Task<LeaveResult> CleanupAsync(ulong guildId, ILavalinkPlayer? player, bool joinWasNeverInvoked) =>
        CleanupAsync(guildId, player, joinWasNeverInvoked, recovery: false);

    /// <summary>
    /// Runs one cleanup phase with its own deadline and translates its outcome into a phase state.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="phase">The phase supplied for this operation.</param>
    /// <param name="action">The cancellation request for waiting and supported downstream operations.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    private async Task<LeavePhaseState> PhaseAsync(ulong guildId, string phase, Func<CancellationToken, Task> action)
    {
        // Fresh cleanup deadline; never reuse the cancelled join token.
        using var deadline = new CancellationTokenSource(options.Value.LeaveDeadline);
        try
        {
            await action(deadline.Token);
            return LeavePhaseState.Succeeded;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Playback cleanup phase failed. Guild={GuildId} Phase={Phase}", guildId, phase);
            return LeavePhaseState.Failed;
        }
    }
}
