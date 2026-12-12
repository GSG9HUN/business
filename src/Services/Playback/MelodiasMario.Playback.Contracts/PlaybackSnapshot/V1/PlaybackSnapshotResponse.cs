namespace MelodiasMario.Playback.Contracts.PlaybackSnapshot.V1;

/// <summary>A null track means there is no active playback. Failed reads must stay errors.</summary>
public sealed record PlaybackSnapshotResponse(ulong GuildId, PlaybackTrack? Track);
