using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps CommandReceipt to the existing playlist schema.</summary>
internal sealed class CommandReceiptConfiguration : IEntityTypeConfiguration<CommandReceipt>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CommandReceipt> builder)
    {
        builder.ToTable("playlist_command_receipts");
        builder.HasKey(item => item.CommandId);
        builder.Property(item => item.CommandId)
            .HasColumnName("command_id");
        builder.Property(item => item.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)");
        builder.Property(item => item.CommandType)
            .HasColumnName("command_type");
        builder.Property(item => item.SavedCount)
            .HasColumnName("saved_count");
    }
}
