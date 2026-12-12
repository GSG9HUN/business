namespace MelodiasMario.MobileGateway.Features.Search.Responses;

/// <summary>Public mobile JSON contract independent of internal Discovery responses.</summary>
public sealed record MusicSearchCapabilityResponse(
    string ProviderId,
    bool SupportsTrackSearch,
    bool SupportsPlaylistSearch,
    bool CanEnqueue,
    string? UnavailableReason,
    bool SupportsPagination = false);
