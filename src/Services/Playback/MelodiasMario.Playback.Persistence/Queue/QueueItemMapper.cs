using System.Linq.Expressions;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Persistence.Queue.Entities;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>
/// Maps queue entities to immutable contracts while preserving source, batch, and playback-operation metadata.
/// </summary>
public static class QueueItemMapper
{
    /// <summary>Projects the queue contract without loading transport and rollback columns.</summary>
    internal static readonly Expression<Func<GuildQueueItemEntity, QueueItemRecord>> Projection = entity =>
        new QueueItemRecord(
            entity.Id,
            entity.GuildId,
            entity.Position,
            entity.TrackIdentifier,
            entity.SourceQuery,
            entity.SourceSearchMode,
            entity.RequestedBy,
            entity.State,
            entity.BatchId,
            entity.BatchItemId,
            entity.AddedAtUtc,
            entity.PlayedAtUtc,
            entity.SkippedAtUtc
        )
        {
            RequestedByDisplayName = entity.RequestedByDisplayName,
            EnqueueGroupId = entity.EnqueueGroupId,
            BatchPosition = entity.BatchPosition,
            PlaybackOperationId = entity.PlaybackOperationId
        };

    private static readonly Func<GuildQueueItemEntity, QueueItemRecord> Map = Projection.Compile();

    /// <summary>Applies the same projection to a tracked item after a mutation.</summary>
    public static QueueItemRecord ToRecord(GuildQueueItemEntity entity) => Map(entity);
}
