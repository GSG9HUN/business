using Lavalink4NET;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Cleanup;

internal sealed class VoiceLifecycleTransport(
    IAudioService audioService,
    GuildPlaybackSessions sessions,
    PlaybackRemoteProbe probe,
    PlayerRecovery recovery,
    LavalinkCleanupAdapter playbackCleanupService,
    IOptions<PlaybackLifecycleOptions> options,
    ILogger<VoiceLifecycleTransport> logger) : IVoiceLifecycleTransport
{
    public TimeSpan LeaveDeadline => options.Value.LeaveDeadline;

    public async Task<bool> HasPlayerAsync(ulong guildId, CancellationToken cancellationToken)
    {
        if (await audioService.Players.GetPlayerAsync(guildId, cancellationToken) is not null)
        {
            return true;
        }

        // A pending-start scan without an owned generation uses durable node evidence.
        if (sessions.CaptureCurrent(guildId) is not { } current)
        {
            return false;
        }

        var remote = await recovery.ProbeAsync(guildId, cancellationToken);
        logger.LogInformation("Join reconciliation. Guild={GuildId} Generation={Generation} " +
            "Registered=false SdkConnected={SdkConnected} Remote={Remote} Reason=MissingSdkRegistration",
            guildId, current.Generation, current.Player.ConnectionState.IsConnected, remote);
        if (remote != RemotePlayerState.Missing || !sessions.IsCurrent(current) ||
            await audioService.Players.GetPlayerAsync(guildId, cancellationToken) is not null)
        {
            throw new PlaybackOperationBusyException("Voice player ownership is being reconciled.");
        }

        return false;
    }

    public Task<bool> IsSessionGoneAsync(string nodeAddress, string nodeSessionId, CancellationToken cancellationToken) =>
        probe.IsSessionGoneAsync(nodeAddress, nodeSessionId, cancellationToken);

    public Task<LeaveResult> CleanupAsync(ulong guildId, PlayerHandle? player) =>
        playbackCleanupService.CleanupAsync(guildId, player is null ? null : sessions.Players.Resolve(player), false);

    public void ObserveCleanup(Task<LeaveResult> cleanup, ulong guildId) => _ = ObserveCleanupAsync(cleanup, guildId);

    private async Task ObserveCleanupAsync(Task<LeaveResult> cleanupTask, ulong guildId)
    {
        try
        {
            var result = await cleanupTask.ConfigureAwait(false);

            if (!result.FullySucceeded)
            {
                logger.LogWarning(
                    "Disconnected player cleanup remains pending. "
                    + "Guild={GuildId} Result={@Result}",
                    guildId,
                    result);

                return;
            }

            logger.LogInformation(
                "Disconnected player cleanup completed. Guild={GuildId}",
                guildId);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Disconnected player cleanup failed. Guild={GuildId}",
                guildId);
        }
    }
}
