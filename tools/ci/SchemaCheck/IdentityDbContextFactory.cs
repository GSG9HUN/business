using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore.Design;

namespace SchemaCheck;

/// <summary>Exposes the IdentityDbContext model to EF tooling without starting the application.</summary>
public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    /// <inheritdoc />
    public IdentityDbContext CreateDbContext(string[] args)
    {
        return new IdentityDbContext(ModelOptions.Create<IdentityDbContext>());
    }
}
