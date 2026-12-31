namespace MelodiasMario.Discovery.Contracts.Lyrics;

/// <summary>A synchronized line with its start offset in milliseconds.</summary>
public sealed record LyricLineResponse(long TimestampMillis, string Text);
