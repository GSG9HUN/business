namespace MelodiasMario.Playlists.Contracts.CreatePlaylistSnapshot;

/// <summary>Version one. Actor and guild come from the authenticated request.</summary>
public sealed record CreatePlaylistSnapshotContract(string RequestId, string Name, SnapshotItem[] Tracks);

public sealed record SnapshotItem(long OccurrenceId, string Identifier, string Url);

public sealed record CreateSnapshotResponse(long? PlaylistId, string? ErrorCode);
