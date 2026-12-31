using Microsoft.EntityFrameworkCore;

namespace SchemaCheck;

/// <summary>Isolates CI snapshots from the service assemblies and their SQL migration histories.</summary>
internal static class ModelOptions
{
    /// <summary>Uses the runtime PostgreSQL provider without a database connection.</summary>
    public static DbContextOptions<TContext> Create<TContext>() where TContext : DbContext
    {
        return new DbContextOptionsBuilder<TContext>().UseNpgsql(options => options.MigrationsAssembly(typeof(ModelOptions).Assembly))
            .Options;
    }
}
