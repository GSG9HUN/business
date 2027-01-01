namespace MelodiasMario.Playback.Core.PlaylistIntegration;

/// <summary>Describes a stored track independently of the transport that encoded it.</summary>
public sealed record DecodedTrack(
    string Title,
    string Author,
    string Identifier,
    string? SourceName,
    string? Uri,
    string? ArtworkUri,
    TimeSpan Duration,
    bool IsSeekable,
    bool IsLiveStream
);
