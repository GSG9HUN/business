using Lavalink4NET.Socket;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Observes native Lavalink socket sessions without replacing
/// the SDK protocol implementation.
/// </summary>
public sealed class RecoverySocketFactory(
    NodeOwnership ownership,
    ILavalinkSocketFactory factory,
    LavalinkRoutes routes,
    PlaybackInterruptionMonitor interruptions) : ILavalinkSocketFactory
{
    public ILavalinkSocket Create(IOptions<LavalinkSocketOptions> options)
    {
        var socket = factory.Create(options)
            ?? throw new InvalidOperationException("No Lavalink socket.");

        return new RecoverySocket(socket, routes, ownership, interruptions);
    }
}
