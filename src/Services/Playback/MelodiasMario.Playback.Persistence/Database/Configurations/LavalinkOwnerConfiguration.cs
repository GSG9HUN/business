using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playback.Persistence.Database.Configurations;

/// <summary>Binds LavalinkOwnerEntity to the existing lavalink_owner schema.</summary>
internal sealed class LavalinkOwnerConfiguration : IEntityTypeConfiguration<LavalinkOwnerEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LavalinkOwnerEntity> builder)
    {
        builder.ToTable("lavalink_owner", "public");
        builder.HasKey(row => row.Singleton);

        builder.Property(row => row.Singleton)
            .HasColumnName("singleton")
            .ValueGeneratedNever();

        builder.Property(row => row.Epoch)
            .HasColumnName("epoch")
            .HasDefaultValue(0L);

        builder.Property(row => row.Origin)
            .HasColumnName("origin");

        builder.Property(row => row.SessionId)
            .HasColumnName("session_id");
    }
}
