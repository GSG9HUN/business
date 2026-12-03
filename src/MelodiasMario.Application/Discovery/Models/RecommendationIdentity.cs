namespace MelodiasMario.Application.Discovery.Models;

/// <summary>Transfers one existing recent-history source/display exclusion without taking ownership of runtime state.</summary>
/// <param name="Source">The stable source identity.</param>
/// <param name="Name">The normalized display identity.</param>
public sealed record RecommendationIdentity(string Source, string Name);
