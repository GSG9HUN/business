namespace MelodiasMario.MobileGateway.Features.Search.Responses;

/// <summary>Public mobile JSON contract independent of internal Discovery responses.</summary>
public sealed record MusicSearchResultResponse(
    string Id,
    string ProviderId,
    string Kind,
    string Title,
    string? Creator,
    string? ThumbnailUrl,
    int? DurationSeconds,
    int? ItemCount,
    string? CanonicalUrl,
    bool CanEnqueue,
    string? UnavailableReason = null);
