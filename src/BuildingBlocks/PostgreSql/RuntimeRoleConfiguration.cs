using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.PostgreSql;

/// <summary>Maps PostgreSQL role metadata as a keyless, read-only view.</summary>
internal sealed class RuntimeRoleConfiguration : IEntityTypeConfiguration<RuntimeRole>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RuntimeRole> builder)
    {
        builder.HasNoKey();
        builder.ToView("pg_roles", "pg_catalog");
        builder.Property(role => role.Id)
            .HasColumnName("oid");
        builder.Property(role => role.Name)
            .HasColumnName("rolname");
        builder.Property(role => role.Superuser)
            .HasColumnName("rolsuper");
        builder.Property(role => role.CreateDatabase)
            .HasColumnName("rolcreatedb");
        builder.Property(role => role.CreateRole)
            .HasColumnName("rolcreaterole");
        builder.Property(role => role.Replication)
            .HasColumnName("rolreplication");
        builder.Property(role => role.BypassRowSecurity)
            .HasColumnName("rolbypassrls");
    }
}
