using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

public sealed class RecoveryMetricsTests
{
    [Fact]
    public void StagesPublishOneCounterAndDurationEvenWhenDisposedTwice()
    {
        var samples = new ConcurrentBag<(string Name, string Outcome, double Value)>();
        void Capture(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            var labels = tags.ToArray().ToDictionary(pair => pair.Key, pair => pair.Value);
            if (labels.GetValueOrDefault("action") as string == "test_stage")
            {
                samples.Add((instrument.Name, (string)labels["outcome"]!, value));
            }
        }

        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, current) =>
        {
            if (instrument.Meter.Name == "MelodiasMario.Playback.Recovery")
            {
                current.EnableMeasurementEvents(instrument);
            }
        };

        listener.SetMeasurementEventCallback<long>((i, v, t, _) => Capture(i, v, t));
        listener.SetMeasurementEventCallback<double>((i, v, t, _) => Capture(i, v, t));
        listener.Start();

        var stage = new RecoveryMetrics.Stage("test_stage", Stopwatch.GetTimestamp());

        stage.Complete();
        stage.Dispose();
        stage.Dispose();

        new RecoveryMetrics.Stage("test_stage", Stopwatch.GetTimestamp()).Dispose();

        Assert.Equal(4, samples.Count);
        foreach (var outcome in new[] { "success", "failure" })
        {
            Assert.Contains(("playback.recovery.operations", outcome, 1d), samples);
            Assert.Contains(samples, s => s.Name == "playback.recovery.duration" && s.Outcome == outcome && s.Value >= 0);
        }
    }
}
