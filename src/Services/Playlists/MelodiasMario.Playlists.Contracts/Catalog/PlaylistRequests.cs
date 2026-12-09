namespace MelodiasMario.Playlists.Contracts.Catalog;

/// <summary>Internal v1 requests. The authenticated route supplies the guild.</summary>
public sealed record CreatePlaylistRequest(string Name);

public sealed record RenamePlaylistRequest(string Name, string? ExpectedName);

public sealed record ArtworkRequest(string? ArtworkUri, string? ExpectedName = null);

public sealed record EncodedTrack(string Source, string Identifier, string Url);

public sealed record AppendRequest(string? CommandId, string? ExpectedName, EncodedTrack Track);

public sealed record ImportRequest(string? CommandId, string Name, EncodedTrack[] Tracks);

public sealed record PlaylistWriteReply(string Status, long? PlaylistId = null, int SavedCount = 0);

public sealed record SettleCommandRequest(string CommandId, string Type);

public sealed record SettleCommandReply([property: System.Text.Json.Serialization.JsonRequired] bool Committed);
