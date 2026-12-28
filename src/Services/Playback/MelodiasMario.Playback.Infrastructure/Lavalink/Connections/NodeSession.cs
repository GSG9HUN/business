namespace MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

/// <summary>
/// Identifies one physical Lavalink node session.
/// </summary>
public sealed record NodeSession(Uri Origin, string Id);
