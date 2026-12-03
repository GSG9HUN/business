namespace MelodiasMario.Application.Discovery.Models;

/// <summary>Transfers source metadata and an opaque durable identity without exposing provider SDK types.</summary>
/// <param name="TrackIdentifier">The existing serialized source track.</param>
/// <param name="SourceName">The provider source name.</param>
/// <param name="SourceIdentifier">The provider-local source identity.</param>
/// <param name="Title">The source title.</param>
/// <param name="Author">The source artist.</param>
/// <param name="Uri">The source URI, when available.</param>
/// <param name="ArtworkUri">The artwork URI, when available.</param>
/// <param name="Duration">The provider duration.</param>
/// <param name="IsLiveStream">Whether the source is a live stream.</param>
public sealed record DiscoveryTrack(
    string TrackIdentifier,
    string? SourceName,
    string SourceIdentifier,
    string Title,
    string Author,
    Uri? Uri,
    Uri? ArtworkUri,
    TimeSpan Duration,
    bool IsLiveStream
);
