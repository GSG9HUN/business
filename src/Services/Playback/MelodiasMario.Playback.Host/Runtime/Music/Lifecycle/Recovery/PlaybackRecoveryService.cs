using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>Scans durable attempts independently of the track starter used by event subscriptions.</summary>
public sealed class PlaybackRecoveryService(
    RecoverPlaybackUseCase recoverPlaybackUseCase,
    IQueueRepository queueRepository,
    IOptions<PlaybackLifecycleOptions> options,
    ILogger<PlaybackRecoveryService> logger)
{
    /// <summary>
    /// Reconciles unresolved durable starts against the current player and remote node state.
    /// </summary>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task RecoverPendingAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var pending = await queueRepository.GetPendingStartsAsync(cancellationToken: cancellationToken);

        foreach (var guildId in pending.Select(item => item.GuildId)
            .Distinct())
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(options.Value.LeaveDeadline);
            try
            {
                if (!await recoverPlaybackUseCase.ExecuteAsync(guildId, deadline.Token))
                {
                    logger.LogWarning("Pending start requires remote evidence. Guild={GuildId}", guildId);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Guild recovery remains pending. Guild={GuildId}", guildId);
            }
        }
    }
}
