using MelodiasMario.Playback.Persistence.AudioEffects;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Persistence;

[Trait("Category", "Unit")]
public sealed class FilterPresetRepositoryTests
{
    private readonly FilterPresetRepository<PlaybackDbContext> _presets;

    public FilterPresetRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<PlaybackDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var factory = new Mock<IDbContextFactory<PlaybackDbContext>>();
        factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new PlaybackDbContext(options));
        _presets = new(factory.Object, async (operation, token) =>
        {
            await using var context = new PlaybackDbContext(options);
            return await operation(context, token);
        });
    }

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
        Assert.Equal(definition, updated.DefinitionJson);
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
            await _presets.SaveAsync(7, $"item{index:00}", 2, "{\"equalizerUnit\":\"dB\"}", 42, false);
        }

        await _presets.SaveAsync(8, "aaa", 2, "{\"equalizerUnit\":\"dB\"}", 42, false);
        Assert.Equal(11, await _presets.CountAsync(7));
        var first = await _presets.ListAsync(7, 1);
        Assert.Equal(10, first.Count);
        Assert.Equal("item01", first[0].Name);
        Assert.Equal("item11", Assert.Single(await _presets.ListAsync(7, 2)).Name);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _presets.ListAsync(7, 0));
    }
}
