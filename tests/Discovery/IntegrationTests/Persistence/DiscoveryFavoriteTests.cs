using MelodiasMario.Discovery.Core.Favorites.Models;
using MelodiasMario.Discovery.Persistence.Database;
using MelodiasMario.Discovery.Persistence.Favorites;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Npgsql;
using Testcontainers.PostgreSql;

namespace MelodiasMario.Discovery.Tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class DiscoveryFavoriteTests
{
    [Fact]
    public async Task ConcurrentSavesPreserveOneOriginalRowPerUser()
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

        var favorites = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "002_favorites.sql"));
        await using var install = owner.CreateCommand(favorites);
        await install.ExecuteNonQueryAsync();

        foreach (var migration in new[] { "003_readiness.sql", "004_favorite_realtime.sql", "005_operation_origin.sql" })
        {
            var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, migration));
            await using var apply = owner.CreateCommand(script);

            await apply.ExecuteNonQueryAsync();
        }

        var connection = new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Username = "discovery_runtime",
            Password = password
        };
        await using var runtime = NpgsqlDataSource.Create(connection.ConnectionString);
        var options = new DbContextOptionsBuilder<DiscoveryDbContext>().UseNpgsql(runtime)
            .Options;
        var contextFactory = new PooledDbContextFactory<DiscoveryDbContext>(options);
        var repository = new FavoriteRepository(contextFactory);
        var track = new FavoriteSource("spotify", "123", "original", "Title", "Author");
        var key = track.TrackKey();
        var saves = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            repository.AddAsync(ulong.MaxValue, key, track.Encoded, track.Title, track.Author, default)));

        var id = Assert.Single(saves.Select(item => item.Id).Distinct());
        var duplicate = await repository.AddAsync(ulong.MaxValue, key, "changed", "Other", "New", default);
        Assert.Equal("original", duplicate.TrackIdentifier);
        Assert.Equal(1, await repository.CountAsync(ulong.MaxValue, default));
        Assert.Null(await repository.GetAsync(42, id, default));
        Assert.False(await repository.RemoveAsync(42, id, default));
        var other = await repository.AddAsync(42, key, "other", "Other", "Author", default);
        Assert.NotEqual(id, other.Id);
        Assert.Equal(id, (await repository.FindByTrackKeyAsync(ulong.MaxValue, key, default))!.Id);
        Assert.True(await repository.RemoveAsync(ulong.MaxValue, id, default));
        Assert.Equal(other, Assert.Single(await repository.ListAsync(42, 1, default)));

        await using var denied = runtime.CreateCommand("UPDATE favorite_track SET user_id = 1");
        var error = await Assert.ThrowsAsync<PostgresException>(() => denied.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
