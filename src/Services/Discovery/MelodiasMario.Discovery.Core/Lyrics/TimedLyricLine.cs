namespace MelodiasMario.Discovery.Core.Lyrics;

/// <summary>Text starting at an offset in milliseconds from the beginning of a track.</summary>
public sealed record TimedLyricLine(long TimestampMillis, string Text);
