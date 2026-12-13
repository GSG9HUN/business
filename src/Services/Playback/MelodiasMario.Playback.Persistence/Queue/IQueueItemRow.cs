using MelodiasMario.Playback.Core.Queue.Models;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>Scalar columns used by the playback queries against the active EF model.</summary>
public interface IQueueItemRow
{
    Guid EnqueueGroupId
    {
        get;
    }
    long Id
    {
        get;
    }
    ulong GuildId
    {
        get;
    }
    long? BatchId
    {
        get;
    }
    int BatchPosition
    {
        get;
    }
    long? BatchItemId
    {
        get;
    }
    int Position
    {
        get;
    }
    string TrackIdentifier
    {
        get;
    }
    string? SourceQuery
    {
        get;
    }
    string? SourceSearchMode
    {
        get;
    }
    string? RequestedBy
    {
        get;
    }
    string? RequestedByDisplayName
    {
        get;
    }
    Guid? PlaybackOperationId
    {
        get;
    }
    QueueItemState State
    {
        get;
    }
    DateTimeOffset AddedAtUtc
    {
        get;
    }
    DateTimeOffset? PlayedAtUtc
    {
        get;
    }
    DateTimeOffset? SkippedAtUtc
    {
        get;
    }
}
