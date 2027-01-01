namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>A fresh READY invalidates pending loss evidence. RESUMED retains the same epoch.</summary>
public sealed class GatewaySessions
{
    private long _epoch;
    internal long Epoch => Interlocked.Read(ref _epoch);
    internal long Created() => Interlocked.Increment(ref _epoch);
}
