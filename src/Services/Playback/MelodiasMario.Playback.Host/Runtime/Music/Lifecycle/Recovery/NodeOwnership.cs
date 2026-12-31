using System.Text.Json;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>One writer per Playback deployment. Never infer revocation from time or an unreachable origin.</summary>
public sealed class NodeOwnership(PlaybackRemoteProbe probe, LavalinkProcessFence fence, ILogger<NodeOwnership> logger)
{
    internal PlaybackLease? Lease
    {
        private get; set;
    }

    internal static async Task<bool> CanPublishAsync(NodeSession? owner, NodeSession target, bool resumed, NodeSession? local, Func<NodeSession, Task<bool>> gone)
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

    internal async Task AcquireAsync(NodeSession next, bool resumed, NodeSession? local, CancellationToken ct)
    {
        var lease = Lease ?? throw new InvalidOperationException("Missing Playback owner lease.");
        var (epoch, owner) = await lease.ReadNodeAsync(ct);
        var attempts = 0;

        while (!await CanPublishAsync(owner, next, resumed, local,
            old => RetireAsync(lease.ReadNodeAsync, epoch, old, next, ct)))
        {
            if (attempts++ % 10 == 0)
            {
                logger.LogWarning("Waiting for verified revocation of Lavalink ownership at epoch {Epoch}", epoch);
            }

            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }

        ct.ThrowIfCancellationRequested();
        fence.Bind(next, checked(epoch + 1));
        await lease.CommitNodeAsync(epoch, next, ct);
        probe.RememberHandoff(owner, next);
    }

    internal async Task<bool> RetireAsync(Func<CancellationToken, Task<(long, NodeSession?)>> readOwner,
        long epoch, NodeSession old,
        NodeSession next, CancellationToken ct)
    {
        using var remote = CancellationTokenSource.CreateLinkedTokenSource(ct);
        remote.CancelAfter(TimeSpan.FromSeconds(3));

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

        deadline.CancelAfter(TimeSpan.FromSeconds(10));

        var token = deadline.Token;

        await probe.RequireFreshSessionAsync(next, token);

        if (await readOwner(token) != (epoch, old))
        {
            throw new InvalidOperationException("Stale node handoff.");
        }

        using var stage = new RecoveryMetrics.Stage("process_fence", System.Diagnostics.Stopwatch.GetTimestamp());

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
