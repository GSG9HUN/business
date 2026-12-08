namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>An authorized ID, optionally pinned to the name resolved by a Discord command.</summary>
public sealed record PlaylistMutationTarget(ulong GuildId, long PlaylistId, string? ExpectedName = null);
