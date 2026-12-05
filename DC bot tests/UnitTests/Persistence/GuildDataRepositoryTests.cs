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
        var guildDataRepository = CreateGuildDataRepository();

        var isPremium = await guildDataRepository.IsPremiumAsync(GuildId);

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
        var guildDataRepository = CreateGuildDataRepository();
        var expiry = expiryMinutes.HasValue
            ? DateTimeOffset.UtcNow.AddMinutes(expiryMinutes.Value)
            : (DateTimeOffset?)null;

        await guildDataRepository.UpsertPremiumAsync(GuildId, enabled, expiry);

        var isPremium = await guildDataRepository.IsPremiumAsync(GuildId);

        Assert.Equal(expected, isPremium);
        Assert.False(await guildDataRepository.IsPremiumAsync(OtherGuildId));
    }

    [Fact]
    public async Task EnsureGuildExistsAsync_PreservesExistingPremiumAndVoiceSettings()
    {
        var guildDataRepository = CreateGuildDataRepository();

        await guildDataRepository.UpsertPremiumAsync(GuildId, true, null);
        await guildDataRepository.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await guildDataRepository.EnsureGuildExistsAsync(GuildId);

        Assert.True(await guildDataRepository.IsPremiumAsync(GuildId));

        var settings = await guildDataRepository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.True(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
    }

    [Fact]
    public async Task GetTwentyFourSevenSettingsAsync_MissingGuild_ReturnsDisabledDefaults()
    {
        var guildDataRepository = CreateGuildDataRepository();

        var settings = await guildDataRepository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
        Assert.Null(settings.VoiceChannelId);
        Assert.Null(settings.TextChannelId);
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_Disabling_PreservesChannelsAndPremium()
    {
        var guildDataRepository = CreateGuildDataRepository();

        await guildDataRepository.UpsertPremiumAsync(GuildId, true, null);
        await guildDataRepository.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await guildDataRepository.SetTwentyFourSevenSettingsAsync(GuildId, false, null, null);

        var settings = await guildDataRepository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
        Assert.True(await guildDataRepository.IsPremiumAsync(GuildId));
    }

    [Fact]
    public async Task UpsertPremiumAsync_PreservesVoiceSettings()
    {
        var guildDataRepository = CreateGuildDataRepository();

        await guildDataRepository.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await guildDataRepository.UpsertPremiumAsync(GuildId, true, null);
        await guildDataRepository.UpsertPremiumAsync(GuildId, false, null);

        var settings = await guildDataRepository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.True(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
        Assert.False(await guildDataRepository.IsPremiumAsync(GuildId));
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_UpdatesOnlyRequestedGuild()
    {
        var guildDataRepository = CreateGuildDataRepository();

        await guildDataRepository.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        var otherSettings = await guildDataRepository.GetTwentyFourSevenSettingsAsync(OtherGuildId);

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
        var guildDataRepository = CreateGuildDataRepository();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            guildDataRepository.SetTwentyFourSevenSettingsAsync(
                GuildId,
                true,
                (ulong?)voiceChannelId,
                (ulong?)textChannelId));

        var settings = await guildDataRepository.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_ZeroGuildId_IsRejected()
    {
        var guildDataRepository = CreateGuildDataRepository();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            guildDataRepository.SetTwentyFourSevenSettingsAsync(0, true, 100, 200));
    }

    private static GuildDataRepository CreateGuildDataRepository()
    {
        var dbContextOptions = new DbContextOptionsBuilder<BotDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        var dbContextFactory = new Mock<IDbContextFactory<BotDbContext>>();

        dbContextFactory.Setup(item => item.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new BotDbContext(dbContextOptions));

        return new GuildDataRepository(dbContextFactory.Object);
    }
}
