namespace MelodiasMario.Playback.Contracts.PlaybackSnapshot.V1;

/// <summary>Internal request for a guild whose membership has already been authorized by the host.</summary>
public sealed record PlaybackSnapshotRequest(ulong GuildId);
