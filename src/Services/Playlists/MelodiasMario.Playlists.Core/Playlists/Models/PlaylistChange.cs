namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>A committed catalog change with its optional originating mobile operation.</summary>
public sealed record PlaylistChange(long Version, long PlaylistId, string EventName, string? OriginOperationId);
