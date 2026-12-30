namespace MelodiasMario.Discovery.Contracts.Lyrics;

/// <summary>Full text for all clients and optional chronological lines for synchronized views.</summary>
public sealed record LyricsResponse(string? Text, IReadOnlyList<LyricLineResponse>? Lines = null);
