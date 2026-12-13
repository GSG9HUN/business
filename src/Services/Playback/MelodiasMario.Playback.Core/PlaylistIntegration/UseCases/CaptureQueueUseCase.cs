using System.Collections.Immutable;

namespace MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;

public sealed record QueueCapture(QueueSnapshot? Snapshot, QueueSnapshotResult Result);

public sealed class CaptureQueueUseCase(IQueueSnapshotReader queueSnapshotReader)
{
    public async Task<QueueCapture> ExecuteAsync(
        ulong guildId, ulong userId, string requestId, string name,
        IReadOnlyList<string>? queueItemIds, IReadOnlyList<string>? trackUrls, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var ids = queueItemIds?.ToArray();
        var urls = trackUrls?.ToArray();

        if (ids is null || urls is null || ids.Length == 0 || ids.Length != urls.Length)
        {
            return Failure("InvalidQueueSnapshot");
        }

        var unique = new HashSet<long>();
        var ordered = new List<long>(ids.Length);

        foreach (var value in ids)
        {
            if (!long.TryParse(value, out var id) || id <= 0 || !unique.Add(id))
            {
                return Failure("InvalidQueueSnapshot");
            }

            ordered.Add(id);
        }

        var items = await queueSnapshotReader.ReadAsync(guildId, ordered, cancellationToken);
        var lookup = new Dictionary<long, QueueOccurrence>();

        foreach (var item in items)
        {
            if (item.GuildId != guildId || !unique.Contains(item.Id) || !lookup.TryAdd(item.Id, item))
            {
                return Failure("QueueSnapshotUnavailable");
            }
        }

        var tracks = ImmutableArray.CreateBuilder<CapturedTrack>(ordered.Count);
        long duration = 0;
        string? artwork = null;

        for (var index = 0; index < ordered.Count; index++)
        {
            if (!lookup.TryGetValue(ordered[index], out var item))
            {
                return Failure("QueueSnapshotUnavailable");
            }

            var url = urls[index];

            if (string.IsNullOrWhiteSpace(item.Identifier) || item.Identifier.Length > 1024
                || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || url.Length > 1024
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || string.IsNullOrWhiteSpace(uri.Host) || uri.UserInfo.Length != 0 || item.Url != url)
            {
                return Failure("InvalidSnapshotTrack", index + 1);
            }

            tracks.Add(new CapturedTrack(item.Id, item.Identifier, url));
            duration += item.Duration;
            artwork ??= item.ArtworkUri;
        }

        var snapshot = new QueueSnapshot(guildId, userId, requestId, name, tracks.MoveToImmutable());
        return new QueueCapture(snapshot, new QueueSnapshotResult(null, Count: ordered.Count,
            Duration: (int)Math.Min(duration, int.MaxValue), ArtworkUri: artwork));
    }

    private static QueueCapture Failure(string code, int? number = null) =>
        new(null, new QueueSnapshotResult(code, number));
}
