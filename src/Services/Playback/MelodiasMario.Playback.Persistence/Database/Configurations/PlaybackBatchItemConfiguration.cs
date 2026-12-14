using MelodiasMario.Playback.Persistence.Queue.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playback.Persistence.Database.Configurations;

/// <summary>
/// Configures PostgreSQL storage, keys, and relationships for playback batch item.
/// </summary>
public class PlaybackBatchItemConfiguration : IEntityTypeConfiguration<PlaybackBatchItemEntity>
{

    /// <inheritdoc/>
    public void Configure(EntityTypeBuilder<PlaybackBatchItemEntity> builder)
    {
        builder.Property(item => item.IsRemoved)
            .HasColumnName("is_removed");
        builder.Property(item => item.EnqueueGroupId)
            .HasColumnName("enqueue_group_id");
        builder.ToTable("playback_batch_items");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id");
        builder.Property(x => x.BatchId)
            .HasColumnName("batch_id");
        builder.Property(x => x.Position)
            .HasColumnName("position");
        builder.Property(x => x.TrackIdentifier)
            .HasColumnName("track_identifier")
            .IsRequired();
        builder.Property(x => x.SourceQuery)
            .HasColumnName("source_query");
        builder.Property(x => x.SourceSearchMode)
            .HasColumnName("source_search_mode");
        builder.Property(x => x.RequestedByDisplayName)
            .HasColumnName("requested_by_display_name")
            .HasMaxLength(128);
        builder.Property(x => x.RequestedBy)
            .HasColumnName("requested_by");
        builder.Property(x => x.AddedAtUtc)
            .HasColumnName("added_at_utc");
        builder.HasIndex(x => new { x.BatchId, x.Position })
            .IsUnique();
        builder.HasOne(x => x.Batch)
            .WithMany()
            .HasForeignKey(x => x.BatchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
