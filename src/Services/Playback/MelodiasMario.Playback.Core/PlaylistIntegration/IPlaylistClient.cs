namespace MelodiasMario.Playback.Core.PlaylistIntegration;

/// <summary>Playback sends only captured values. A retry must reuse the same request and tracks.</summary>
public interface IPlaylistClient
{
    Task<SnapshotSaveResult> CreateAsync(QueueSnapshot snapshot, CancellationToken cancellationToken);

    Task<OrderedPlaylist?> ReadAsync(PlaylistSelection selection, CancellationToken cancellationToken);
}
