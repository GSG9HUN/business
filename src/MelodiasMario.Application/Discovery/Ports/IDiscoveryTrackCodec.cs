using MelodiasMario.Application.Discovery.Models;

namespace MelodiasMario.Application.Discovery.Ports;

/// <summary>Decodes existing durable track identities at the provider boundary.</summary>
public interface IDiscoveryTrackCodec
{
    /// <summary>Decodes a source identity, preserving provider parse failures for the consuming workflow to handle.</summary>
    DiscoveryTrack Decode(string trackIdentifier);
}
