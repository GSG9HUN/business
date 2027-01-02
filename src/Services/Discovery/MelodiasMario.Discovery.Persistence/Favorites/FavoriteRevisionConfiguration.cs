using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Discovery.Persistence.Favorites;

/// <summary>Binds FavoriteRevisionEntity to the existing favorite_revisions schema.</summary>
internal sealed class FavoriteRevisionConfiguration : IEntityTypeConfiguration<FavoriteRevisionEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FavoriteRevisionEntity> builder)
    {
        builder.ToTable("favorite_revisions", "public");
        builder.HasKey(row => row.UserId);

        builder.Property(row => row.UserId)
            .HasColumnName("user_id")
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(row => row.Version)
            .HasColumnName("version");

        builder.Property(row => row.Origins)
            .HasColumnName("origins")
            .HasColumnType("text[]");
    }
}
