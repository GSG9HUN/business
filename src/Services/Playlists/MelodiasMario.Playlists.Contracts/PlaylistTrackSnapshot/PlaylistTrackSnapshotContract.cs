namespace MelodiasMario.Playlists.Contracts.PlaylistTrackSnapshot;

public sealed record PlaylistTrackSnapshotContract(ulong GuildId, long PlaylistId, string Name, StoredTrack[] Tracks);

public sealed record StoredTrack(int OrderNumber, string Source, string Identifier, string Url);
