using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Playback.Models;

/// <summary>One operation survives selection, durable claim, transport and recovery.</summary>
public sealed record TrackStartRequest(
    PlaybackSession Session,
    Guid OperationId,
    PlaybackStartReason Reason,
    long? QueueItemId = null,
    string? Replacement = null,
    ControlReservation? Reservation = null,
    PlaybackResumeOptions? Resume = null,
    IReadOnlyList<long>? ExpectedIds = null);
