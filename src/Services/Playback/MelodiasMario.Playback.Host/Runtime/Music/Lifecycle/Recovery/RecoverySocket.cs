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
    private readonly CancellationTokenSource _stop = new();
    private Task? _switch;

    public string Label => inner.Label;

    public event AsyncEventHandler<ConnectionClosedEventArgs>? ConnectionClosed
    {
        add => inner.ConnectionClosed += value;
        remove => inner.ConnectionClosed -= value;
    }

    public async ValueTask RunAsync(CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stop.Token);

        try
        {
            await inner.RunAsync(linked.Token);
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
    }

    public async ValueTask<IPayload?> ReceiveAsync(CancellationToken cancellationToken)
    {
        using var read = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stop.Token);
        var receive = inner.ReceiveAsync(read.Token).AsTask();

        if (_switch is { } signal && await Task.WhenAny(receive, signal) == signal)
        {
            await _stop.CancelAsync();
            try
            {
                await receive;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }

            return null;
        }

        var payload = await receive;

        switch (payload)
        {
            case ReadyPayload ready:
                var next = new NodeSession(routes.Candidate, ready.SessionId);
                await ownership.AcquireAsync(next, ready.SessionResumed, routes.Current, cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();
                routes.Ready(ready.SessionId);
                _switch = routes.SwitchRequested;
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
        _stop.Cancel();
        inner.Dispose();
        _stop.Dispose();
    }
}
