using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Discovery.Persistence.Search;

/// <summary>Binds UserMusicSettingsEntity to the existing user_music_settings schema.</summary>
internal sealed class UserMusicSettingsConfiguration : IEntityTypeConfiguration<UserMusicSettingsEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<UserMusicSettingsEntity> builder)
    {
        builder.ToTable("user_music_settings", "public");
        builder.HasKey(row => row.UserId);

        builder.Property(row => row.UserId)
            .HasColumnName("user_id")
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(row => row.SearchPickerEnabled)
            .HasColumnName("search_picker_enabled")
            .HasDefaultValue(false);
    }
}
