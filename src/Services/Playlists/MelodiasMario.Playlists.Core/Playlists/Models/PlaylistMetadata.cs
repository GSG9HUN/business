namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>
/// Identifies a saved playlist and its owning guild.
/// </summary>
public sealed record PlaylistMetadata(long Id, ulong GuildId, string Name, string? ArtworkUri);
