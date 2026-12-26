using System.Diagnostics.Metrics;
using System.Text.Json;
using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Events;
using MelodiasMario.MobileGateway.Realtime.Publishing;
using Microsoft.AspNetCore.SignalR.Protocol;

namespace MelodiasMario.MobileGateway.Realtime;

/// <summary>Records JSON size and local demand without storing payloads or client identifiers.</summary>
internal static class RealtimeMetrics
{
    private static readonly Meter Meter = new("MelodiasMario.MobileGateway.Realtime");
    private static readonly Histogram<long> Payload = Meter.CreateHistogram<long>("mobile.payload.bytes", "By");
    private static readonly Histogram<int> Connections = Meter.CreateHistogram<int>("mobile.subscribers");
    private static readonly Counter<long> Reads = Meter.CreateCounter<long>("mobile.rest.reads");

    private static readonly JsonHubProtocol Protocol = new();
    private static readonly Histogram<long> Candidates = Meter.CreateHistogram<long>("mobile.queue.candidate.bytes", "By");
    private static readonly Counter<long> OwnerReads = Meter.CreateCounter<long>("gateway.playback.reads");

    internal static bool IsSmaller(QueueSnapshotEvent snapshot, QueueDeltaEvent delta)
    {
        var revision = new QueueRevisionEvent(GuildId: delta.GuildId, StreamVersion: delta.StreamVersion);
        var snapshotBytes = Protocol.GetMessageBytes(new InvocationMessage(MobileRealtimeEventNames.QueueSnapshotChanged, [snapshot])).Length;
        var deltaBytes = Protocol.GetMessageBytes(new InvocationMessage(MobileRealtimeEventNames.QueueDelta, [delta])).Length;
        var revisionBytes = Protocol.GetMessageBytes(new InvocationMessage(MobileRealtimeEventNames.QueueRevision, [revision])).Length;

        var incrementalBytes = deltaBytes + revisionBytes;

        Candidates.Record(snapshotBytes, new KeyValuePair<string, object?>("format", "snapshot"));

        Candidates.Record(incrementalBytes, new KeyValuePair<string, object?>("format", "delta"));

        return incrementalBytes < snapshotBytes;
    }

    internal static void RecordOwnerRead(string operation) =>
        OwnerReads.Add(1L, new KeyValuePair<string, object?>("operation", operation));

    internal static bool Enabled => Payload.Enabled || Connections.Enabled;

    // One sample per logical publication, before the per-user authorization checks.
    internal static void Record<T>(RealtimeTopic topic, string operation, T payload, int subscribers)
    {
        if (!Enabled || subscribers == 0)
        {
            return;
        }

        var stream = new KeyValuePair<string, object?>("topic", topic.ToString());
        var name = new KeyValuePair<string, object?>("operation", operation);

        Connections.Record(subscribers, stream, name);

        if (!Payload.Enabled)
        {
            return;
        }

        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload, JsonSerializerOptions.Web).Length;
        Payload.Record(bytes, stream, name);
    }

    internal static void RecordRead(HttpContext context)
    {
        if (!Reads.Enabled || !HttpMethods.IsGet(context.Request.Method))
        {
            return;
        }

        var template = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;

        if (template?.StartsWith("/api/", StringComparison.Ordinal) == true)
        {
            Reads.Add(1L, new KeyValuePair<string, object?>("route", template));
        }
    }
}
