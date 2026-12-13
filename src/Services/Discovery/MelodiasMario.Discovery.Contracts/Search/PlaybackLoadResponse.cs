namespace MelodiasMario.Discovery.Contracts.Search;

/// <summary>Ordered, encoded occurrences for approved Playback callers. Only search candidates are capped.</summary>
public sealed record PlaybackLoadResponse(bool IsPlaylist, string[] Tracks);
