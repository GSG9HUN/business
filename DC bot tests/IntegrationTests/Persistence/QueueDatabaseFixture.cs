using DC_bot.Db;
using DC_bot.DependencyInjection;
using MelodiasMario.Playback.Core.Queue;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace DC_bot_tests.IntegrationTests.Persistence;

/// <summary>Uses the registered repository and real PostgreSQL transactions. Each test owns a distinct guild.</summary>
public sealed class QueueDatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine").Build();
    private ServiceProvider _services = null!;

    public string ConnectionString => _container.GetConnectionString();
    public IQueueRepository Queue => _services.GetRequiredService<IQueueRepository>();
    public T Get<T>() where T : notnull => _services.GetRequiredService<T>();
    public Task<BotDbContext> OpenAsync() => _services.GetRequiredService<IDbContextFactory<BotDbContext>>().CreateDbContextAsync();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        _services = new ServiceCollection().AddPersistenceServices(ConnectionString).BuildServiceProvider();
        await using var db = await OpenAsync();
        await db.Database.MigrateAsync();
        Assert.False(db.Database.HasPendingModelChanges());
    }

    public async Task DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}
