namespace MelodiasMario.Playback.Core.DiscoveryIntegration;

/// <summary>Captures a single immutable source before any Discovery request.</summary>
public interface ICurrentTrackReader
{
    Task<TrackSeed?> CaptureAsync(ulong guildId, CancellationToken cancellationToken);
}
