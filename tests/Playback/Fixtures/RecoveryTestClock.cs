namespace MelodiasMario.Playback.Tests.Fixtures;

internal sealed class RecoveryTestClock : TimeProvider
{
    internal long Seconds
    {
        get; set;
    }
    public override long TimestampFrequency => 1;
    public override long GetTimestamp() => Seconds;
    internal void Advance(long seconds) => Seconds += seconds;
}
