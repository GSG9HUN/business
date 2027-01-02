using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps SnapshotReceipt to the existing playlist schema.</summary>
internal sealed class SnapshotReceiptConfiguration : IEntityTypeConfiguration<SnapshotReceipt>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SnapshotReceipt> builder)
    {
        builder.ToTable("playlist_snapshot_receipts");
        builder.HasKey(item => new { item.GuildId, item.UserId, item.RequestId });
        builder.Property(item => item.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)");
        builder.Property(item => item.UserId)
            .HasColumnName("user_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)");
        builder.Property(item => item.RequestId)
            .HasColumnName("request_id")
            .HasMaxLength(128);
        builder.Property(item => item.Fingerprint)
            .HasColumnName("fingerprint")
            .HasMaxLength(64);
        builder.Property(item => item.PlaylistId)
            .HasColumnName("playlist_id");
    }
}
