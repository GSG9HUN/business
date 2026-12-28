using Lavalink4NET.Events;
using Lavalink4NET.Protocol.Payloads;
using Lavalink4NET.Socket;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Tracks physical Lavalink session readiness while delegating
/// transport operations to the native SDK.
/// </summary>
internal sealed class RecoverySocket(
    ILavalinkSocket inner,
    LavalinkRoutes routes,
    NodeOwnership ownership) : ILavalinkSocket
{
    public string Label => inner.Label;

    public event AsyncEventHandler<ConnectionClosedEventArgs>? ConnectionClosed
    {
        add => inner.ConnectionClosed += value;
        remove => inner.ConnectionClosed -= value;
    }

    public ValueTask RunAsync(CancellationToken cancellationToken) =>
        inner.RunAsync(cancellationToken);

    public async ValueTask<IPayload?> ReceiveAsync(CancellationToken cancellationToken)
    {
        var payload = await inner.ReceiveAsync(cancellationToken);

        switch (payload)
        {
            case ReadyPayload ready:
                var next = new NodeSession(routes.Candidate, ready.SessionId);
                await ownership.AcquireAsync(next, ready.SessionResumed, routes.Current, cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();
                routes.Ready(ready.SessionId);
                break;

            case null:
                routes.Offline();
                break;
        }

        return payload;
    }

    public void Dispose()
    {
        routes.Offline();
        inner.Dispose();
    }
}
