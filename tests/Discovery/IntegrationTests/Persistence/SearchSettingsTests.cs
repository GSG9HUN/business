using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.Discovery.Persistence.Database;
using MelodiasMario.Discovery.Persistence.Search;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Npgsql;
using Testcontainers.PostgreSql;

namespace MelodiasMario.Discovery.Tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class SearchSettingsTests
{
    [Fact]
    public async Task DiscoveryRuntimeCanUpsertOnlyItsPickerValues()
    {
        await using var container = new PostgreSqlBuilder("postgres:16-alpine").WithDatabase("discovery_db").Build();
        await container.StartAsync();
        await using var owner = NpgsqlDataSource.Create(container.GetConnectionString());
        var password = Guid.NewGuid().ToString("N");
        await using var createRole = owner.CreateCommand($"CREATE ROLE discovery_runtime LOGIN PASSWORD '{password}'");
        await createRole.ExecuteNonQueryAsync();
        var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "001_search_picker.sql"));
        await using var migrate = owner.CreateCommand(sql);
        await migrate.ExecuteNonQueryAsync();

        var connection = new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Username = "discovery_runtime",
            Password = password
        };
        await using var runtime = NpgsqlDataSource.Create(connection.ConnectionString);
        var options = new DbContextOptionsBuilder<DiscoveryDbContext>().UseNpgsql(runtime)
            .Options;
        var contextFactory = new PooledDbContextFactory<DiscoveryDbContext>(options);
        var configure = new ConfigureSearchPickerUseCase(new SearchSettingsRepository(contextFactory));
        Assert.False(await configure.ExecuteAsync(42, null, default));
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => configure.ExecuteAsync(ulong.MaxValue, true, default)));
        Assert.True(await configure.ExecuteAsync(ulong.MaxValue, null, default));
        Assert.False(await configure.ExecuteAsync(42, null, default));
        Assert.False(await configure.ExecuteAsync(ulong.MaxValue, false, default));
        Assert.False(await configure.ExecuteAsync(ulong.MaxValue, null, default));

        foreach (var statement in new[] { "DELETE FROM user_music_settings", "UPDATE user_music_settings SET user_id = 1", "SELECT * FROM discovery_schema_migrations" })
        {
            await using var denied = runtime.CreateCommand(statement);
            var error = await Assert.ThrowsAsync<PostgresException>(() => denied.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }
}
