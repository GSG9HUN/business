namespace MelodiasMario.Discovery.Api.Search.Models;

/// <summary>A result exposed to the gateway without leaking the internal provider model.</summary>
internal sealed record SearchItemReply(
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
    string? UnavailableReason
);
