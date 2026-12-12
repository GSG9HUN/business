namespace MelodiasMario.Discovery.Contracts.Search;

/// <summary>Search terms travel in the request body. Actor and guild come from the signed token.</summary>
public sealed record SearchRequest(string? Provider, string? Kind, string? Query, string? PageToken);
