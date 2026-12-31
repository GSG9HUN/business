using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Persistence;

/// <summary>Apply owner SQL as the migrator. All operations under test use the restricted runtime login.</summary>
public sealed class PlaybackDatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("playback_db").Build();
    private ServiceProvider _services = null!;

    public string ConnectionString => new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
    {
        Username = "playback_runtime",
        Password = "only-for-this-container"
    }.ConnectionString;

    public IQueueRepository Queue => Get<IQueueRepository>();
    public T Get<T>() where T : notnull => _services.GetRequiredService<T>();
    public Task<PlaybackDbContext> OpenAsync() => Get<IDbContextFactory<PlaybackDbContext>>().CreateDbContextAsync();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        static string Script(string name)
        {
            return File.ReadAllText(
                Path.Combine(
                    AppContext.BaseDirectory,
                    "PlaybackSql",
                    name + ".sql"
                )
            );
        }

        await ExecuteAdminAsync(
            "CREATE ROLE playback_runtime LOGIN PASSWORD 'only-for-this-container'"
        );

        await ExecuteAdminAsync(Script("001_initial_schema"));
        await ExecuteAdminAsync(Script("grant_runtime"));
        await ExecuteAdminAsync(Script("002_realtime_payload"));
        await ExecuteAdminAsync(Script("003_lavalink_owner"));
        await ExecuteAdminAsync(Script("004_command_origin"));
        await ExecuteAdminAsync(Script("005_operation_origin"));

        _services = new ServiceCollection()
            .AddLogging()
            .AddPlaybackStorage(ConnectionString)
            .BuildServiceProvider();
    }

    public async Task ExecuteAdminAsync(string sql)
    {
        await using var db = new NpgsqlConnection(_container.GetConnectionString());
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _container.DisposeAsync();
    }
}
