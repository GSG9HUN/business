using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using MelodiasMario.Playback.Persistence.Database;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Adapts the owner database session to the runtime's Lavalink node identities.</summary>
public sealed class PlaybackLease : IAsyncDisposable, IPlaybackNodeLease<NodeSession>
{
    private readonly PostgreSqlPlaybackLease _lease;

    /// <summary>Retains the acquired owner session until all workers have stopped.</summary>
    private PlaybackLease(PostgreSqlPlaybackLease lease) => _lease = lease;

    /// <summary>Acquires the exclusive Playback lease before starting the runtime.</summary>
    public static async Task<PlaybackLease> AcquireAsync(string connectionString, CancellationToken ct) =>
        new(await PostgreSqlPlaybackLease.AcquireAsync(connectionString, ct));

    /// <summary>Resolves the current owner without creating a runtime session for an empty row.</summary>
    public async Task<(long, NodeSession?)> ReadNodeAsync(CancellationToken ct)
    {
        var (epoch, node) = await _lease.ReadNodeAsync(ct);
        return (epoch, node is { } owner ? new NodeSession(owner.Origin, owner.Id) : null);
    }

    /// <summary>Publishes the verified successor at the observed epoch.</summary>
    public Task CommitNodeAsync(long epoch, NodeSession next, CancellationToken ct) =>
        _lease.CommitNodeAsync(epoch, next.Origin, next.Id, ct);

    /// <summary>Monitors the same session throughout the runtime lifetime.</summary>
    public Task WatchAsync(CancellationToken ct) => _lease.WatchAsync(ct);

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _lease.DisposeAsync();
}
