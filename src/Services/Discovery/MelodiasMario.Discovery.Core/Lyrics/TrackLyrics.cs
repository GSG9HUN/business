namespace MelodiasMario.Discovery.Core.Lyrics;

/// <summary>Complete readable lyrics with optional chronological, synchronized lines.</summary>
public sealed record TrackLyrics(string Text, IReadOnlyList<TimedLyricLine> Lines);
