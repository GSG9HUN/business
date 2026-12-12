namespace MelodiasMario.Playback.Core.Lifecycle.Sessions;

/// <summary>Ownership is valid only for this exact generation and player binding.</summary>
public sealed record PlaybackSession(ulong GuildId, long Generation, PlayerHandle Player);
