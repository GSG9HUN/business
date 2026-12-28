using MelodiasMario.Identity.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace MelodiasMario.Identity.Tests.Persistence;

public sealed class IdentityDatabaseFixture : IAsyncLifetime
{
    private const string RuntimeRole = "identity_runtime";
    private const string RuntimePassword = "disposable-fixture-password";

    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("identity_db")
        .Build();

    private ServiceProvider? _serviceProvider;

    public string RuntimeConnectionString
    {
        get;
        private set;
    } = string.Empty;

    public IServiceScope CreateScope()
    {
        return (_serviceProvider ?? throw new InvalidOperationException("The database fixture is not initialized."))
            .CreateScope();
    }

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();

        await using var ownerConnection = new NpgsqlConnection(_postgresContainer.GetConnectionString());

        await ownerConnection.OpenAsync();

        await ExecuteAsync(ownerConnection, """
            CREATE ROLE identity_runtime LOGIN PASSWORD 'disposable-fixture-password'
            NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
            """);

        await ExecuteScriptAsync(ownerConnection, "001_initial_schema.sql");
        await ExecuteScriptAsync(ownerConnection, "002_guild_realtime.sql");
        await ExecuteScriptAsync(ownerConnection, "003_guild_membership.sql");
        await ExecuteScriptAsync(ownerConnection, "grant_runtime.sql");

        await ExecuteAsync(ownerConnection, "CREATE DATABASE identity_legacy_fixture");
        await ExecuteAsync(ownerConnection, "REVOKE CONNECT ON DATABASE identity_legacy_fixture FROM PUBLIC");

        RuntimeConnectionString = new NpgsqlConnectionStringBuilder(_postgresContainer.GetConnectionString())
        {
            Username = RuntimeRole,
            Password = RuntimePassword,
            Pooling = false
        }.ConnectionString;

        var services = new ServiceCollection();

        services.AddIdentityPersistence(RuntimeConnectionString);

        _serviceProvider = services.BuildServiceProvider(validateScopes: true);
    }

    public async Task DisposeAsync()
    {
        if (_serviceProvider is not null)
        {
            await _serviceProvider.DisposeAsync();
        }

        await _postgresContainer.DisposeAsync();
    }

    private static async Task ExecuteScriptAsync(NpgsqlConnection connection, string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Sql", fileName);
        var sql = await File.ReadAllTextAsync(path);

        await ExecuteAsync(connection, sql);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);

        await command.ExecuteNonQueryAsync();
    }
}
