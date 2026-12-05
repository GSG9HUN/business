using DC_bot.Db;
using DC_bot.Entities.MobileApps;
using DC_bot.Repositories.MobileAppUserSettings;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Profile.UseCases;
using Microsoft.EntityFrameworkCore;
using Moq;
using Testcontainers.PostgreSql;

namespace DC_bot_tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class ProfileSettingsOwnershipIntegrationTests
{
    [Fact]
    public async Task UpdateProfileSettings_PreservesExistingPreferencesAndOtherUsers()
    {
        const ulong userId = 42;
        const ulong otherUserId = 43;

        await using var postgres = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .Build();

        await postgres.StartAsync();

        var dbContextOptions = new DbContextOptionsBuilder<BotDbContext>()
            .UseNpgsql(postgres.GetConnectionString())
            .Options;

        var dbContextFactory = new Mock<IDbContextFactory<BotDbContext>>();

        dbContextFactory.Setup(item => item.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new BotDbContext(dbContextOptions));

        await using var dbContext = new BotDbContext(dbContextOptions);

        await dbContext.Database.EnsureCreatedAsync();

        dbContext.MobileAppUsers.AddRange(
            new MobileAppUserEntity { DiscordUserId = userId, Username = "first" },
            new MobileAppUserEntity { DiscordUserId = otherUserId, Username = "second" });

        await dbContext.SaveChangesAsync();

        var profileSettingsRepository = new LegacyProfileSettingsRepository(
            new MobileAppUserSettingsRepository(dbContextFactory.Object));

        var defaults = await profileSettingsRepository.GetOrCreateAsync(userId, CancellationToken.None);
        await profileSettingsRepository.GetOrCreateAsync(otherUserId, CancellationToken.None);

        // Read the persisted value before the update so PostgreSQL timestamp precision
        // is the same on both sides of the comparison.
        var otherDefaults = await profileSettingsRepository.GetOrCreateAsync(otherUserId, CancellationToken.None);

        Assert.Equal("en", defaults.LanguageCode);
        Assert.Equal("system", defaults.Theme);
        Assert.True(defaults.HapticFeedbackEnabled);
        Assert.True(defaults.SoundEffectsEnabled);
        Assert.False(defaults.TelemetryEnabled);

        var updateProfileSettingsUseCase = new UpdateProfileSettingsUseCase(profileSettingsRepository);

        var initial = await updateProfileSettingsUseCase.ExecuteAsync(
            userId,
            new ProfileSettingsPatch("hu", "dark", false, null, true),
            CancellationToken.None);

        Assert.Equal(ProfileSettingsUpdateStatus.Success, initial.Status);

        var result = await updateProfileSettingsUseCase.ExecuteAsync(
            userId,
            new ProfileSettingsPatch(null, " LIGHT ", null, false, null),
            CancellationToken.None);

        var other = await profileSettingsRepository.GetOrCreateAsync(otherUserId, CancellationToken.None);

        Assert.Equal(ProfileSettingsUpdateStatus.Success, result.Status);
        Assert.NotNull(result.Settings);
        Assert.Equal("hu", result.Settings.LanguageCode);
        Assert.Equal("light", result.Settings.Theme);
        Assert.False(result.Settings.HapticFeedbackEnabled);
        Assert.False(result.Settings.SoundEffectsEnabled);
        Assert.True(result.Settings.TelemetryEnabled);
        Assert.Equal(otherDefaults, other);
    }
}
