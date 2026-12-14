using System.Text.Json.Nodes;
using MelodiasMario.Playback.Core.AudioEffects;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class FilterPresetTransactionTests(PlaybackDatabaseFixture database) : IClassFixture<PlaybackDatabaseFixture>
{
    [Fact]
    public async Task ConcurrentCreatesUseTheRegisteredRetryPolicyAndRetainJsonAndGuildOwnership()
    {
        var repository = database.Get<IAudioEffectPresetRepository>();
        const string definition = "{\"equalizerUnit\":\"dB\",\"equalizer\":[{\"band\":1,\"gainDb\":6}]}";
        var results = await Task.WhenAll(repository.SaveAsync(7, "demo", 2, definition, 11, false),
            repository.SaveAsync(7, "demo", 2, definition, 12, false));
        Assert.Single(results, created => created);
        Assert.True(await repository.SaveAsync(8, "demo", 2, "{\"equalizerUnit\":\"dB\"}", 11, false));
        var stored = await repository.GetAsync(7, "demo");
        Assert.NotNull(stored);
        Assert.Equal(results[0] ? 11UL : 12UL, stored.UpdatedBy);
        Assert.Equal(2, stored.SchemaVersion);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(definition), JsonNode.Parse(stored.DefinitionJson)));
        Assert.True(await repository.DeleteAsync(8, "demo"));
        Assert.Equal(1, await repository.CountAsync(7));
    }
}
