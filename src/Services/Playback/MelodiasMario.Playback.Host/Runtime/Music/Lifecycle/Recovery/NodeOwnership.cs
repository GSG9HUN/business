using System.Text.Json;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>One writer per Playback deployment. Never infer revocation from time or an unreachable origin.</summary>
public sealed class NodeOwnership(PlaybackRemoteProbe probe, ILogger<NodeOwnership> logger)
{
    internal PlaybackLease? Lease { private get; set; }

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

        while (true)
        {
            ct.ThrowIfCancellationRequested();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));

            try
            {
                if (await CanPublishAsync(owner, next, resumed, local, old => probe.IsSessionGoneAsync(old.Origin.GetLeftPart(UriPartial.Authority), old.Id, timeout.Token)))
                {
                    break;
                }
            }
            catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or OperationCanceledException or JsonException)
            {
                // Transport failures are never proof that the previous player stopped.
            }

            if (attempts++ % 10 == 0)
            {
                logger.LogWarning("Waiting for verified revocation of Lavalink ownership at epoch {Epoch}", epoch);
            }

            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }

        await lease.CommitNodeAsync(epoch, next, ct);
    }
}
