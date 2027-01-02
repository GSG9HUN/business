using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Exposes pg_catalog.pg_auth_members as a read-only source.</summary>
internal sealed class RoleMembershipConfiguration : IEntityTypeConfiguration<RoleMembership>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RoleMembership> builder)
    {
        builder.HasNoKey();
        builder.ToView("pg_auth_members", "pg_catalog");
        builder.Property(row => row.Member)
            .HasColumnName("member");
    }
}
