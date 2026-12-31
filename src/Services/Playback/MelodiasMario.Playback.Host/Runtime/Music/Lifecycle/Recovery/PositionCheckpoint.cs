namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

internal sealed record PositionCheckpoint(long Generation, Guid Attempt, int Seconds, bool Paused, long Timestamp)
{
    internal bool IsDirty(PositionCheckpoint last)
    {
        if (Generation != last.Generation || Attempt != last.Attempt || Paused != last.Paused)
        {
            return true;
        }

        var elapsed = TimeProvider.System.GetElapsedTime(last.Timestamp, Timestamp).TotalSeconds;
        var delta = Seconds - last.Seconds;
        return delta != 0 && (Paused || delta < 0 || elapsed >= 15 || delta > elapsed * 2 + 2);
    }
}
