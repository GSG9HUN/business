using System.Text.Json;
using MelodiasMario.Playback.Core.AudioEffects;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class FilterPresetRepositoryTests(PlaybackDatabaseFixture database) : IClassFixture<PlaybackDatabaseFixture>
{
    private readonly IAudioEffectPresetRepository _presets = database.Get<IAudioEffectPresetRepository>();

    [Fact]
    public async Task OverwriteAndDeleteStayWithinGuildAndPreserveSchemaAndAuthor()
    {
        Assert.True(await _presets.SaveAsync(7, "demo", 2, "{\"equalizerUnit\":\"dB\"}", 42, false));
        Assert.True(await _presets.SaveAsync(8, "demo", 2, "{\"equalizerUnit\":\"dB\"}", 12, false));
        const string definition = "{\"equalizerUnit\":\"dB\"}";
        Assert.False(await _presets.SaveAsync(7, "demo", 2, definition, 56, false));
        Assert.Equal(42UL, (await _presets.GetAsync(7, "demo"))!.UpdatedBy);
        Assert.True(await _presets.SaveAsync(7, "demo", 2, definition, 56, true));
        var updated = await _presets.GetAsync(7, "demo");
        Assert.NotNull(updated);
        Assert.Equal(56UL, updated.UpdatedBy);
        Assert.Equal(2, updated.SchemaVersion);
        Assert.Equal(JsonSerializer.Deserialize<Dictionary<string, string>>(definition),
            JsonSerializer.Deserialize<Dictionary<string, string>>(updated.DefinitionJson));
        Assert.True(await _presets.DeleteAsync(7, "demo"));
        Assert.False(await _presets.DeleteAsync(7, "demo"));
        Assert.Null(await _presets.GetAsync(7, "demo"));
        Assert.Equal(12UL, (await _presets.GetAsync(8, "demo"))!.UpdatedBy);
    }

    [Fact]
    public async Task ListOrdersAndPagesOnlyTheRequestedGuild()
    {
        for (var index = 11; index >= 1; index--)
        {
            await _presets.SaveAsync(17, $"item{index:00}", 2, "{\"equalizerUnit\":\"dB\"}", 42, false);
        }

        await _presets.SaveAsync(18, "aaa", 2, "{\"equalizerUnit\":\"dB\"}", 42, false);
        Assert.Equal(11, await _presets.CountAsync(17));
        var first = await _presets.ListAsync(17, 1);
        Assert.Equal(10, first.Count);
        Assert.Equal("item01", first[0].Name);
        Assert.Equal("item11", Assert.Single(await _presets.ListAsync(17, 2)).Name);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _presets.ListAsync(17, 0));
    }
}
