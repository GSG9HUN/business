namespace MelodiasMario.Discovery.Api.Search.Models;

/// <summary>Search and enqueue operations exposed by one configured provider.</summary>
internal sealed record SearchCapabilityReply(
    string ProviderId,
    bool SupportsTrackSearch,
    bool SupportsPlaylistSearch,
    bool CanEnqueue,
    string? UnavailableReason,
    bool SupportsPagination
);
