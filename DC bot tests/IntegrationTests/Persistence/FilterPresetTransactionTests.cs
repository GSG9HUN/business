using System.Text.Json.Nodes;
using DC_bot.Db;
using DC_bot.DependencyInjection;
using MelodiasMario.Playback.Core.AudioEffects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace DC_bot_tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class FilterPresetTransactionTests
{
    [Fact]
    public async Task ConcurrentCreatesUseTheRegisteredRetryPolicyAndRetainJsonAndGuildOwnership()
    {
        await using var container = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await container.StartAsync();
        await using var services = new ServiceCollection()
            .AddPersistenceServices(container.GetConnectionString())
            .BuildServiceProvider();
        var factory = services.GetRequiredService<IDbContextFactory<BotDbContext>>();
        await using var database = await factory.CreateDbContextAsync();
        await database.Database.EnsureCreatedAsync();

        var repository = services.GetRequiredService<IAudioEffectPresetRepository>();
        const string definition = "{\"equalizerUnit\":\"dB\",\"equalizer\":[{\"band\":1,\"gainDb\":6}]}";
        var results = await Task.WhenAll(repository.SaveAsync(7, "demo", 2, definition, 11, false),
            repository.SaveAsync(7, "demo", 2, definition, 12, false));
        Assert.Single(results, created => created);
        Assert.True(await repository.SaveAsync(8, "demo", 1, "{}", 11, false));
        var stored = await repository.GetAsync(7, "demo");
        Assert.NotNull(stored);
        Assert.Equal(results[0] ? 11UL : 12UL, stored.UpdatedBy);
        Assert.Equal(2, stored.SchemaVersion);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(definition), JsonNode.Parse(stored.DefinitionJson)));
        Assert.True(await repository.DeleteAsync(8, "demo"));
        Assert.Equal(1, await repository.CountAsync(7));
    }
}
