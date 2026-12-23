namespace MelodiasMario.Playlists.Contracts.Realtime;

/// <summary>
/// Represents a page of playlist events for a specific guild, including the guild ID, head version, and an array of playlist event envelopes.
/// </summary>
/// <param name="GuildId">The ID of the guild.</param>
/// <param name="Head">The head version of the playlist events.</param>
/// <param name="Events">An array of playlist event envelopes.</param>
public sealed record PlaylistEventPage(ulong GuildId, long Head, PlaylistEventEnvelope[] Events);
