namespace MelodiasMario.Playback.Core.Queue.Models;

public sealed record QueueView<TTrack>(IReadOnlyList<TTrack> Waiting, TTrack? Current, IReadOnlyList<long> WaitingIds) where TTrack : class
{
    public bool IsEmpty => Waiting.Count == 0 && Current is null;
}
