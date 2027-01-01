namespace MelodiasMario.Playback.Core.PlaylistIntegration;

/// <summary>Decodes a stored track without exposing a player SDK to queue capture.</summary>
public interface ITrackMetadataDecoder
{
    /// <summary>Returns null for an unsupported historical encoding.</summary>
    DecodedTrack? Decode(string identifier);
}
