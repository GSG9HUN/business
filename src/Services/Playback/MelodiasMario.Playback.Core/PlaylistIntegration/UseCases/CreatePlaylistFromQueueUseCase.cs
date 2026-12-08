using System.Collections.Immutable;

namespace MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;

/// <summary>Freezes mobile selection order before handing the snapshot to Playlists.</summary>
public sealed class CreatePlaylistFromQueueUseCase(IQueueSnapshotReader queueSnapshotReader, IPlaylistClient playlistClient)
{
    public async Task<QueueSnapshotResult> ExecuteAsync(
        ulong guildId, ulong userId, string requestId, string name,
        IReadOnlyList<string>? queueItemIds, IReadOnlyList<string>? trackUrls, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var ids = queueItemIds?.ToArray();
        var urls = trackUrls?.ToArray();

        if (ids is null || urls is null || ids.Length == 0 || ids.Length != urls.Length)
        {
            return new QueueSnapshotResult("InvalidQueueSnapshot");
        }

        var unique = new HashSet<long>();
        var ordered = new List<long>(ids.Length);

        foreach (var value in ids)
        {
            if (!long.TryParse(value, out var id) || id <= 0 || !unique.Add(id))
            {
                return new QueueSnapshotResult("InvalidQueueSnapshot");
            }

            ordered.Add(id);
        }

        var items = await queueSnapshotReader.ReadAsync(guildId, ordered, cancellationToken);
        var lookup = new Dictionary<long, QueueOccurrence>();

        foreach (var item in items)
        {
            if (item.GuildId != guildId || !unique.Contains(item.Id) || !lookup.TryAdd(item.Id, item))
            {
                return new QueueSnapshotResult("QueueSnapshotUnavailable");
            }
        }

        var tracks = ImmutableArray.CreateBuilder<CapturedTrack>(ordered.Count);
        long duration = 0;
        string? artwork = null;

        for (var index = 0; index < ordered.Count; index++)
        {
            if (!lookup.TryGetValue(ordered[index], out var item))
            {
                return new QueueSnapshotResult("QueueSnapshotUnavailable");
            }

            var url = urls[index];

            if (string.IsNullOrWhiteSpace(item.Identifier) || item.Identifier.Length > 1024
                || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || url.Length > 1024
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || string.IsNullOrWhiteSpace(uri.Host) || uri.UserInfo.Length != 0 || item.Url != url)
            {
                return new QueueSnapshotResult("InvalidSnapshotTrack", index + 1);
            }

            tracks.Add(new CapturedTrack(item.Id, item.Identifier, url));
            duration += item.Duration;
            artwork ??= item.ArtworkUri;
        }

        var snapshot = new QueueSnapshot(guildId, userId, requestId, name, tracks.MoveToImmutable());
        var saved = await playlistClient.CreateAsync(snapshot, cancellationToken);

        return new QueueSnapshotResult(saved.ErrorCode, PlaylistId: saved.PlaylistId, Count: ordered.Count,
            Duration: (int)Math.Min(duration, int.MaxValue), ArtworkUri: artwork);
    }
}
