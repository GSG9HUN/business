using DC_bot.Configurations.Shared;
using DC_bot.Entities.Playlists;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DC_bot.Configurations.Playlists;

internal sealed class PlaylistSnapshotReceiptConfiguration : IEntityTypeConfiguration<PlaylistSnapshotReceipt>
{
    public void Configure(EntityTypeBuilder<PlaylistSnapshotReceipt> builder)
    {
        builder.ToTable("playlist_snapshot_receipts");
        builder.HasKey(item => new { item.GuildId, item.UserId, item.RequestId });
        builder.Property(item => item.GuildId).HasColumnName("guild_id").HasGuildIdStorage();
        builder.Property(item => item.UserId).HasColumnName("user_id").HasGuildIdStorage();
        builder.Property(item => item.RequestId).HasColumnName("request_id").HasMaxLength(128);
        builder.Property(item => item.Fingerprint).HasColumnName("fingerprint").HasMaxLength(64);
        builder.Property(item => item.PlaylistId).HasColumnName("playlist_id");
    }
}
