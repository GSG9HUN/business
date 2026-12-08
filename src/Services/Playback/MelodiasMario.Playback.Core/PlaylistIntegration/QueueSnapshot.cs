using System.Collections.Immutable;

namespace MelodiasMario.Playback.Core.PlaylistIntegration;

public sealed record QueueSnapshot(
    ulong GuildId, ulong UserId, string RequestId, string Name, ImmutableArray<CapturedTrack> Tracks);

public sealed record CapturedTrack(long OccurrenceId, string Identifier, string Url);

public sealed record SnapshotSaveResult(long? PlaylistId, string? ErrorCode);
