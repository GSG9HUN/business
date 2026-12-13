namespace MelodiasMario.Playback.Contracts.Owner.V1;

public sealed record TrackSelection(ulong GuildId, string[] Identifiers);

public sealed record TrackMetadata(string Title, string Author, string Identifier, string? SourceName,
    string? Uri, string? ArtworkUri, TimeSpan Duration, bool IsSeekable, bool IsLiveStream);

public sealed record QueueCaptureRequest(ulong GuildId, string RequestId, string Name, string[]? QueueItemIds, string[]? TrackUrls);
public sealed record QueueCaptureReply(string? ErrorCode, int? TrackNumber, int Duration, string? ArtworkUri, CapturedItem[] Items);
public sealed record CapturedItem(long Id, string Identifier, string Url);
