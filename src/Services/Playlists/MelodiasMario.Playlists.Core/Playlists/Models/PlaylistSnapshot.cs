using System.Collections.Immutable;

namespace MelodiasMario.Playlists.Core.Playlists.Models;

public sealed record PlaylistSnapshot(
    ulong GuildId, ulong UserId, string RequestId, string Name, ImmutableArray<SnapshotTrack> Tracks);

public sealed record SnapshotTrack(long OccurrenceId, string Identifier, string Url);

public sealed record SnapshotResult(long? PlaylistId, string? ErrorCode);

public sealed record StoredPlaylist(ulong GuildId, long PlaylistId, string Name, ImmutableArray<PlaylistTrack> Tracks);
