using DC_bot.Db;
using DC_bot.Repositories.Guilds;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DC_bot_tests.UnitTests.Persistence;

/// <summary>
/// Protects the existing guild persistence behavior during the Identity and Playback split.
/// </summary>
[Trait("Category", "Unit")]
public sealed class GuildDataRepositoryTests
{
    private const ulong GuildId = 123;
    private const ulong OtherGuildId = 456;

    [Fact]
    public async Task IsPremiumAsync_MissingGuild_ReturnsFalse()
    {
        var repository = CreateRepository();

        var isPremium = await repository.IsPremiumAsync(GuildId);

        Assert.False(isPremium);
    }

    [Theory]
    [InlineData(true, null, true)]
    [InlineData(true, 60, true)]
    [InlineData(true, -60, false)]
    [InlineData(false, null, false)]
    [InlineData(false, 60, false)]
    public async Task IsPremiumAsync_UsesFlagAndExpiry(bool enabled, int? expiryMinutes, bool expected)
    {
        var repository = CreateRepository();
        var expiry = expiryMinutes.HasValue
            ? DateTimeOffset.UtcNow.AddMinutes(expiryMinutes.Value)
            : (DateTimeOffset?)null;

        await repository.UpsertPremiumAsync(GuildId, enabled, expiry);

        var isPremium = await repository.IsPremiumAsync(GuildId);

        Assert.Equal(expected, isPremium);
        Assert.False(await repository.IsPremiumAsync(OtherGuildId));
    }

    [Fact]
    public async Task EnsureGuildExistsAsync_PreservesExistingPremiumAndVoiceSettings()
    {
        var repository = CreateRepository();

        await repository.UpsertPremiumAsync(GuildId, true, null);
        await repository.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await repository.EnsureGuildExistsAsync(GuildId);

        Assert.True(await repository.IsPremiumAsync(GuildId));

        var settings = await repository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.True(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
    }

    [Fact]
    public async Task GetTwentyFourSevenSettingsAsync_MissingGuild_ReturnsDisabledDefaults()
    {
        var repository = CreateRepository();

        var settings = await repository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
        Assert.Null(settings.VoiceChannelId);
        Assert.Null(settings.TextChannelId);
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_Disabling_PreservesChannelsAndPremium()
    {
        var repository = CreateRepository();

        await repository.UpsertPremiumAsync(GuildId, true, null);
        await repository.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await repository.SetTwentyFourSevenSettingsAsync(GuildId, false, null, null);

        var settings = await repository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
        Assert.True(await repository.IsPremiumAsync(GuildId));
    }

    [Fact]
    public async Task UpsertPremiumAsync_PreservesVoiceSettings()
    {
        var repository = CreateRepository();

        await repository.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await repository.UpsertPremiumAsync(GuildId, true, null);
        await repository.UpsertPremiumAsync(GuildId, false, null);

        var settings = await repository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.True(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
        Assert.False(await repository.IsPremiumAsync(GuildId));
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_UpdatesOnlyRequestedGuild()
    {
        var repository = CreateRepository();

        await repository.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        var otherSettings = await repository.GetTwentyFourSevenSettingsAsync(OtherGuildId);

        Assert.False(otherSettings.IsEnabled);
        Assert.Null(otherSettings.VoiceChannelId);
        Assert.Null(otherSettings.TextChannelId);
    }

    [Theory]
    [InlineData(null, 200)]
    [InlineData(0, 200)]
    [InlineData(100, null)]
    [InlineData(100, 0)]
    public async Task SetTwentyFourSevenSettingsAsync_InvalidChannels_RejectsEnable(
        int? voiceChannelId,
        int? textChannelId)
    {
        var repository = CreateRepository();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            repository.SetTwentyFourSevenSettingsAsync(
                GuildId,
                true,
                (ulong?)voiceChannelId,
                (ulong?)textChannelId));

        var settings = await repository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_ZeroGuildId_IsRejected()
    {
        var repository = CreateRepository();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.SetTwentyFourSevenSettingsAsync(0, true, 100, 200));
    }

    private static GuildDataRepository CreateRepository()
    {
        var options = new DbContextOptionsBuilder<BotDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        var factory = new Mock<IDbContextFactory<BotDbContext>>();

        factory.Setup(item => item.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new BotDbContext(options));

        return new GuildDataRepository(factory.Object);
    }
}
