namespace MelodiasMario.Discovery.Api.Search.Models;

/// <summary>A page of provider hits in the established search response format.</summary>
internal sealed record SearchPageReply(IReadOnlyList<SearchItemReply> Results, string? NextPageToken, bool IsLimited);
