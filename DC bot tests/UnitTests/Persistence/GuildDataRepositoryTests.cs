using DC_bot.Db;
using DC_bot.Entities.Guilds;
using DC_bot.Repositories.Guilds;
using MelodiasMario.Playback.Persistence.Lifecycle;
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
        var (identity, _) = CreateRepositories();

        var isPremium = await identity.IsPremiumAsync(GuildId);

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
        var (identity, _) = CreateRepositories();
        var expiry = expiryMinutes.HasValue
            ? DateTimeOffset.UtcNow.AddMinutes(expiryMinutes.Value)
            : (DateTimeOffset?)null;

        await identity.UpsertPremiumAsync(GuildId, enabled, expiry);

        var isPremium = await identity.IsPremiumAsync(GuildId);

        Assert.Equal(expected, isPremium);
        Assert.False(await identity.IsPremiumAsync(OtherGuildId));
    }

    [Fact]
    public async Task EnsureGuildExistsAsync_PreservesExistingPremiumAndVoiceSettings()
    {
        var (identity, voice) = CreateRepositories();

        await identity.UpsertPremiumAsync(GuildId, true, null);
        await voice.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await identity.EnsureGuildExistsAsync(GuildId);

        Assert.True(await identity.IsPremiumAsync(GuildId));

        var settings = await voice.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.True(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
    }

    [Fact]
    public async Task GetTwentyFourSevenSettingsAsync_MissingGuild_ReturnsDisabledDefaults()
    {
        var (_, voice) = CreateRepositories();

        var settings = await voice.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
        Assert.Null(settings.VoiceChannelId);
        Assert.Null(settings.TextChannelId);
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_Disabling_PreservesChannelsAndPremium()
    {
        var (identity, voice) = CreateRepositories();

        await identity.UpsertPremiumAsync(GuildId, true, null);
        await voice.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await voice.SetTwentyFourSevenSettingsAsync(GuildId, false, null, null);

        var settings = await voice.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
        Assert.True(await identity.IsPremiumAsync(GuildId));
    }

    [Fact]
    public async Task UpsertPremiumAsync_PreservesVoiceSettings()
    {
        var (identity, voice) = CreateRepositories();

        await voice.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        await identity.UpsertPremiumAsync(GuildId, true, null);
        await identity.UpsertPremiumAsync(GuildId, false, null);

        var settings = await voice.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.True(settings.IsEnabled);
        Assert.Equal<ulong?>(100, settings.VoiceChannelId);
        Assert.Equal<ulong?>(200, settings.TextChannelId);
        Assert.False(await identity.IsPremiumAsync(GuildId));
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_UpdatesOnlyRequestedGuild()
    {
        var (_, voice) = CreateRepositories();

        await voice.SetTwentyFourSevenSettingsAsync(GuildId, true, 100, 200);

        var otherSettings = await voice.GetTwentyFourSevenSettingsAsync(OtherGuildId);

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
        var (_, voice) = CreateRepositories();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            voice.SetTwentyFourSevenSettingsAsync(
                GuildId,
                true,
                (ulong?)voiceChannelId,
                (ulong?)textChannelId));

        var settings = await voice.GetTwentyFourSevenSettingsAsync(GuildId);

        Assert.False(settings.IsEnabled);
    }

    [Fact]
    public async Task SetTwentyFourSevenSettingsAsync_ZeroGuildId_IsRejected()
    {
        var (_, voice) = CreateRepositories();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            voice.SetTwentyFourSevenSettingsAsync(0, true, 100, 200));
    }

    private static (GuildIdentityRepository Identity, PersistentVoiceRepository<BotDbContext, GuildDataEntity> Voice) CreateRepositories()
    {
        var dbContextOptions = new DbContextOptionsBuilder<BotDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        var dbContextFactory = new Mock<IDbContextFactory<BotDbContext>>();

        dbContextFactory.Setup(item => item.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new BotDbContext(dbContextOptions));

        var identity = new GuildIdentityRepository(dbContextFactory.Object);
        var voice = new PersistentVoiceRepository<BotDbContext, GuildDataEntity>(dbContextFactory.Object, identity.EnsureGuildExistsAsync);
        return (identity, voice);
    }
}
