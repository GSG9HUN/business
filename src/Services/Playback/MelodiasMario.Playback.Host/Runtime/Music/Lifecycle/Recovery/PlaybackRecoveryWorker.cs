using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.PersistentVoice;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>One lifetime for the pending-start scan and the shared voice and vote maintenance pass.</summary>
public sealed class PlaybackRecoveryWorker(PlaybackRecoveryService playback, PersistentVoiceRecoveryService voice,
    TimeProvider clock, ILogger<PlaybackRecoveryWorker> logger, NodeHealth health)
{
    private int _running;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _running, 1) != 0)
        {
            throw new InvalidOperationException("Playback recovery is already running.");
        }

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var scan = Task.CompletedTask;
        var monitoring = health.RunAsync(lifetime.Token);
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5), clock);
            var nextScan = DateTimeOffset.MinValue;
            do
            {
                // A long pending-start scan must not delay votes or start a second scan.
                if (scan.IsCompleted && clock.GetUtcNow() >= nextScan)
                {
                    await scan;
                    nextScan = clock.GetUtcNow().AddSeconds(30);
                    scan = ScanAsync(lifetime.Token);
                }

                await voice.MaintainAsync(lifetime.Token);
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        finally
        {
            await lifetime.CancelAsync();
            try
            {
                await Task.WhenAll(scan, monitoring);
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
                // The worker owns this scan until shutdown has drained it.
            }
            finally
            {
                Volatile.Write(ref _running, 0);
            }
        }
    }

    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        try
        {
            await playback.RecoverPendingAsync(cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Pending playback recovery scan failed.");
        }
    }
}
