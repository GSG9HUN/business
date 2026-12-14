namespace MelodiasMario.Playback.Core.Queue.Models;

/// <summary>
/// Carries immutable queue claim result values within Playback.
/// </summary>
/// <param name = "Status">The status value used by this storage contract.</param>
/// <param name = "Claim">The claim value used by this storage contract.</param>
public sealed record QueueClaimResult(QueueClaimStatus Status, QueueStartClaim? Claim = null);
