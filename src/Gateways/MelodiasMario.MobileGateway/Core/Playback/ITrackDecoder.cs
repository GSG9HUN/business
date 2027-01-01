namespace MelodiasMario.MobileGateway.Core.Playback;

/// <summary>Resolves encoded references without requiring a mobile response mapper.</summary>
public interface ITrackDecoder
{
    /// <summary>Returns metadata keyed by identifier, retaining undecodable entries as null.</summary>
    Task<IReadOnlyDictionary<string, TrackMetadata?>> DecodeTracksAsync(
        ulong guildId,
        IEnumerable<string> identifiers,
        CancellationToken cancellationToken
    );
}
