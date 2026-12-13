namespace MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;

/// <summary>Freezes mobile selection order before handing the snapshot to Playlists.</summary>
public sealed class CreatePlaylistFromQueueUseCase(IQueueSnapshotReader queueSnapshotReader, IPlaylistClient playlistClient)
{
    public async Task<QueueSnapshotResult> ExecuteAsync(
        ulong guildId, ulong userId, string requestId, string name,
        IReadOnlyList<string>? queueItemIds, IReadOnlyList<string>? trackUrls, CancellationToken cancellationToken)
    {
        var capture = await new CaptureQueueUseCase(queueSnapshotReader).ExecuteAsync(
            guildId, userId, requestId, name, queueItemIds, trackUrls, cancellationToken);
        if (capture.Snapshot is null)
        {
            return capture.Result;
        }
        var saved = await playlistClient.CreateAsync(capture.Snapshot, cancellationToken);
        return capture.Result with
        {
            ErrorCode = saved.ErrorCode,
            PlaylistId = saved.PlaylistId
        };
    }
}
