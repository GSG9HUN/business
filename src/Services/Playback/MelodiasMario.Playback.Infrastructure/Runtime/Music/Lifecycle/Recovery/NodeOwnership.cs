using System.Text.Json;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>One writer per Playback deployment. Never infer revocation from time or an unreachable origin.</summary>
public sealed class NodeOwnership(PlaybackRemoteProbe probe, LavalinkProcessFence fence, ILogger<NodeOwnership> logger)
{
    private const int LogIntervalAttempts = 10;
    private const int EpochIncrement = 1;
    private const string FenceStage = "process_fence";
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan RemoteProbeTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan HandoffTimeout = TimeSpan.FromSeconds(10);

    /// <summary>The host supplies its exclusive lease before opening either Lavalink connection.</summary>
    internal IPlaybackNodeLease<NodeSession>? Lease
    {
        private get; set;
    }

    /// <summary>Requires a matching local session for resumption or verified retirement before handoff.</summary>
    internal static async Task<bool> CanPublishAsync(
        NodeSession? owner,
        NodeSession target,
        bool resumed,
        NodeSession? local,
        Func<NodeSession, Task<bool>> gone
    )
    {
        if (owner is null)
        {
            return !resumed;
        }

        if (owner == target)
        {
            return resumed && local == owner;
        }

        return !resumed && await gone(owner);
    }

    /// <summary>Publishes the next owner only after fencing and an epoch check.</summary>
    internal async Task AcquireAsync(NodeSession next, bool resumed, NodeSession? local, CancellationToken ct)
    {
        var lease = Lease ?? throw new InvalidOperationException("Missing Playback owner lease.");
        var (epoch, owner) = await lease.ReadNodeAsync(ct);
        var attempts = 0;

        while (!await CanPublishAsync(owner, next, resumed, local,
            old => RetireAsync(lease.ReadNodeAsync, epoch, old, next, ct)))
        {
            if (attempts++ % LogIntervalAttempts == 0)
            {
                logger.LogWarning("Waiting for verified revocation of Lavalink ownership at epoch {Epoch}", epoch);
            }

            await Task.Delay(RetryInterval, ct);
        }

        ct.ThrowIfCancellationRequested();
        fence.Bind(next, checked(epoch + EpochIncrement));
        await lease.CommitNodeAsync(epoch, next, ct);
        probe.RememberHandoff(owner, next);
    }

    /// <summary>Verifies session retirement or fences the old process when ownership is unchanged.</summary>
    internal async Task<bool> RetireAsync(Func<CancellationToken, Task<(long, NodeSession?)>> readOwner,
        long epoch, NodeSession old,
        NodeSession next, CancellationToken ct)
    {
        using var remote = CancellationTokenSource.CreateLinkedTokenSource(ct);
        remote.CancelAfter(RemoteProbeTimeout);

        try
        {
            if (await probe.IsSessionGoneAsync(old.Origin.GetLeftPart(UriPartial.Authority), old.Id, remote.Token))
            {
                return true;
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is HttpRequestException or OperationCanceledException or JsonException or
                InvalidOperationException or FormatException or IOException)
        {
            // A transport error alone never authorizes a new owner.
        }

        if (old.Origin == next.Origin || fence.DirectoryFor(old.Origin) is null || fence.DirectoryFor(next.Origin) is null)
        {
            return false;
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);

        deadline.CancelAfter(HandoffTimeout);

        var token = deadline.Token;

        await probe.RequireFreshSessionAsync(next, token);

        if (await readOwner(token) != (epoch, old))
        {
            throw new InvalidOperationException("Stale node handoff.");
        }

        using var stage = new RecoveryMetrics.Stage(FenceStage, System.Diagnostics.Stopwatch.GetTimestamp());

        if (!await fence.RevokeAsync(old, next, epoch, token))
        {
            return false;
        }

        await probe.RequireFreshSessionAsync(next, token);

        stage.Complete();

        logger.LogWarning("Verified process exit on {Node} before transfer at epoch {Epoch}", old.Origin.Host, epoch);
        return true;
    }
}
