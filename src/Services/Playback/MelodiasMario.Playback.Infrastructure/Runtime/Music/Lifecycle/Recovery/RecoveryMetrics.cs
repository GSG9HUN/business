using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>One result per completed stage. No session, guild or user identifiers in stage labels.</summary>
internal static class RecoveryMetrics
{
    internal static readonly Meter Meter = new("MelodiasMario.Playback.Recovery");
    private static readonly Counter<long> Count = Meter.CreateCounter<long>("playback.recovery.operations");
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("playback.recovery.duration", "s");

    internal static void Record(string action, string outcome, long started)
    {
        var tags = new TagList { { "action", action }, { "outcome", outcome } };
        Count.Add(1, tags);
        Duration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds, tags);
    }

    internal sealed class Stage(string action, long started) : IDisposable
    {
        private string _outcome = "failure";
        private int _closed;
        internal void Complete(string outcome = "success") => _outcome = outcome;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _closed, 1) == 0)
            {
                Record(action, _outcome, started);
            }
        }
    }
}
