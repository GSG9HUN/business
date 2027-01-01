namespace MelodiasMario.MobileGateway.Core.Discovery;

/// <summary>Reads the current playback source for one guild.</summary>
public interface ICurrentTrackReader
{
    /// <summary>Returns no seed when playback is idle or its source cannot be decoded.</summary>
    Task<TrackSeed?> CaptureAsync(ulong guildId, CancellationToken cancellationToken);
}
