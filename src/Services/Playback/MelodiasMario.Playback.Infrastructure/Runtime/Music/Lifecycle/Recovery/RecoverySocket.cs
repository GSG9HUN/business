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
    NodeOwnership ownership,
    PlaybackInterruptionMonitor interruptions) : ILavalinkSocket
{
    private readonly CancellationTokenSource _stop = new();
    private Task? _switch;
    private NodeSession? _published;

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
        if (_published is not null && ReferenceEquals(routes.Current, _published))
        {
            interruptions.Observe(payload);
        }

        switch (payload)
        {
            case ReadyPayload ready:
                {
                    var next = new NodeSession(routes.Candidate, ready.SessionId);
                    var previous = routes.Current;
                    var migration = previous?.Origin != next.Origin;

                    using var stage = previous is null ? null : new RecoveryMetrics.Stage(
                        migration ? "node_migration" : "session_resume",
                        routes.OutageStarted is > 0 and var since ? since : System.Diagnostics.Stopwatch.GetTimestamp());

                    using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stop.Token);

                    try
                    {
                        await ownership.AcquireAsync(next, ready.SessionResumed, previous, lifetime.Token);
                    }
                    catch (Exception ex) when (!cancellationToken.IsCancellationRequested &&
                        ex is IOException or InvalidDataException or HttpRequestException or OperationCanceledException or
                            System.Text.Json.JsonException or FormatException or UnauthorizedAccessException)
                    {
                        await _stop.CancelAsync();
                        return null;
                    }

                    lifetime.Token.ThrowIfCancellationRequested();
                    routes.Ready(ready.SessionId);
                    _published = routes.Current;
                    _switch = routes.SwitchRequested;
                    stage?.Complete(migration || ready.SessionResumed ? "success" : "declined");
                    break;
                }

            case null:
                routes.Offline(_published);
                break;
        }

        return payload;
    }

    public void Dispose()
    {
        routes.Offline(_published);
        _stop.Cancel();
        inner.Dispose();
        _stop.Dispose();
    }
}
