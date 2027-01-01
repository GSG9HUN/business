namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>Coordinates node handoff on the same exclusive lease used by the playback owner.</summary>
/// <typeparam name="TSession">The runtime's immutable node session identity.</typeparam>
public interface IPlaybackNodeLease<TSession> where TSession : class
{
    /// <summary>Reads the current epoch and the last published session, if any.</summary>
    Task<(long, TSession?)> ReadNodeAsync(CancellationToken ct);

    /// <summary>Publishes the successor only when the observed epoch is still current.</summary>
    Task CommitNodeAsync(long epoch, TSession next, CancellationToken ct);
}
