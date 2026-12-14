using Lavalink4NET;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Cleanup;

internal sealed class VoiceLifecycleTransport(
    IAudioService audioService,
    GuildPlaybackSessions sessions,
    PlaybackRemoteProbe probe,
    LavalinkCleanupAdapter playbackCleanupService,
    IOptions<PlaybackLifecycleOptions> options,
    ILogger<VoiceLifecycleTransport> logger) : IVoiceLifecycleTransport
{
    public TimeSpan LeaveDeadline => options.Value.LeaveDeadline;

    public async Task<bool> HasPlayerAsync(ulong guildId, CancellationToken cancellationToken) =>
        await audioService.Players.GetPlayerAsync(guildId, cancellationToken) is not null;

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
