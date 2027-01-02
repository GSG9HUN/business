using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Exposes public.discovery_status as a read-only source.</summary>
internal sealed class DiscoveryStatusConfiguration : IEntityTypeConfiguration<DiscoveryStatus>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DiscoveryStatus> builder)
    {
        builder.HasNoKey();
        builder.ToView("discovery_status", "public");
        builder.Property(row => row.InstalledVersions)
            .HasColumnName("installed_versions");
    }
}
