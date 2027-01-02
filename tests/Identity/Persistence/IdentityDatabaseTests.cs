using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Persistence;
using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace MelodiasMario.Identity.Tests.Persistence;

/// <summary>Exercises the Identity runtime role against its deployed tables.</summary>
public sealed class IdentityDatabaseTests : IClassFixture<IdentityDatabaseFixture>
{
    private readonly IdentityDatabaseFixture _identityDatabaseFixture;

    public IdentityDatabaseTests(IdentityDatabaseFixture identityDatabaseFixture)
    {
        _identityDatabaseFixture = identityDatabaseFixture;
    }

    [Fact]
    public void AddIdentityPersistence_RejectsLegacyDatabaseName()
    {
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() =>
            services.AddIdentityPersistence("Host=localhost;Database=dc_bot;Username=fixture"));
    }

    /// <summary>Includes the guild revision projection while excluding tables owned by other services.</summary>
    [Fact]
    public async Task IdentityDbContext_ContainsOnlyOwnerTables()
    {
        using var scope = _identityDatabaseFixture.CreateScope();
        var dbContextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<IdentityDbContext>>();

        await using var dbContext = await dbContextFactory.CreateDbContextAsync();

        var actualTables = dbContext.Model.GetEntityTypes()
            .Select(entity => entity.GetTableName())
            .OfType<string>()
            .OrderBy(table => table)
            .ToArray();

        var expectedTables = new[]
        {
            "guild_data",
            "guild_language_preferences",
            "guild_list_revisions",
            "guild_premium_audit",
            "mobile_app_sessions",
            "mobile_app_user_settings",
            "mobile_app_users",
            "user_guilds"
        };

        Assert.Equal(expectedTables, actualTables);
    }

    [Fact]
    public async Task LoginAndProfile_PreserveUnsignedSnowflakesAndPartialUpdates()
    {
        const ulong userId = ulong.MaxValue;
        const ulong guildId = ulong.MaxValue - 1;
        const ulong unknownGuildId = 987654;

        using var scope = _identityDatabaseFixture.CreateScope();
        var guildRepository = scope.ServiceProvider.GetRequiredService<IGuildRepository>();
        var guildAccessRepository = scope.ServiceProvider.GetRequiredService<IGuildAccessRepository>();
        var loginUserRepository = scope.ServiceProvider.GetRequiredService<ILoginUserRepository>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var profileSettingsRepository = scope.ServiceProvider.GetRequiredService<IProfileSettingsRepository>();

        await guildRepository.UpsertPremiumAsync(guildId, true, null);

        var user = new DiscordLoginUser(userId, "fixture", "Display", null);
        var identity = new DiscordLoginIdentity(user, new[]
        {
            new DiscordLoginGuild(unknownGuildId, "unknown", null, 0, false),
            new DiscordLoginGuild(guildId, "known", null, ulong.MaxValue, true)
        });

        await loginUserRepository.SynchronizeAsync(identity, CancellationToken.None);

        var storedUser = await userRepository.GetUserAsync(userId, CancellationToken.None);
        var guilds = await guildAccessRepository.GetGuildsForUserAsync(userId, CancellationToken.None);
        var membership = Assert.Single(guilds);
        var defaults = await profileSettingsRepository.GetOrCreateAsync(userId, CancellationToken.None);

        Assert.NotNull(storedUser);
        Assert.Equal(userId, storedUser.DiscordUserId);
        Assert.Equal("Display", storedUser.GlobalName);
        var requesterNames = scope.ServiceProvider.GetRequiredService<IRequesterNameReader>();
        var labels = await requesterNames.GetNamesAsync([userId, unknownGuildId], CancellationToken.None);
        Assert.Equal("Display", labels[userId]);
        Assert.False(labels.ContainsKey(unknownGuildId));
        Assert.Equal(guildId, membership.GuildId);
        Assert.Equal(ulong.MaxValue, membership.Permissions);
        Assert.True(membership.IsOwner);
        Assert.Equal("en", defaults.LanguageCode);
        Assert.Equal("system", defaults.Theme);
        Assert.True(defaults.HapticFeedbackEnabled);
        Assert.True(defaults.SoundEffectsEnabled);
        Assert.False(defaults.TelemetryEnabled);

        var updateProfileSettingsUseCase = new UpdateProfileSettingsUseCase(profileSettingsRepository);

        var firstUpdate = await updateProfileSettingsUseCase.ExecuteAsync(
            userId,
            new ProfileSettingsPatch(" HU ", "dark", false, null, true),
            CancellationToken.None);

        var secondUpdate = await updateProfileSettingsUseCase.ExecuteAsync(
            userId,
            new ProfileSettingsPatch(null, "light", null, false, null),
            CancellationToken.None);

        Assert.Equal(ProfileSettingsUpdateStatus.Success, firstUpdate.Status);
        Assert.Equal(ProfileSettingsUpdateStatus.Success, secondUpdate.Status);
        Assert.NotNull(secondUpdate.Settings);
        Assert.Equal("hu", secondUpdate.Settings.LanguageCode);
        Assert.Equal("light", secondUpdate.Settings.Theme);
        Assert.False(secondUpdate.Settings.HapticFeedbackEnabled);
        Assert.False(secondUpdate.Settings.SoundEffectsEnabled);
        Assert.True(secondUpdate.Settings.TelemetryEnabled);

        var checkGuildAccessUseCase = new CheckGuildAccessUseCase(guildAccessRepository);

        Assert.Equal(
            GuildAccessStatus.Allowed,
            await checkGuildAccessUseCase.ExecuteAsync(userId, guildId, CancellationToken.None));
        Assert.Equal(
            GuildAccessStatus.Forbidden,
            await checkGuildAccessUseCase.ExecuteAsync(userId, unknownGuildId, CancellationToken.None));

        await guildRepository.UpsertPremiumAsync(guildId, true, DateTimeOffset.UtcNow.AddMinutes(-1));

        Assert.Equal(
            GuildAccessStatus.PremiumRequired,
            await checkGuildAccessUseCase.ExecuteAsync(userId, guildId, CancellationToken.None));

        await loginUserRepository.SynchronizeAsync(
            new DiscordLoginIdentity(user, Array.Empty<DiscordLoginGuild>()),
            CancellationToken.None);

        Assert.Empty(await guildAccessRepository.GetGuildsForUserAsync(userId, CancellationToken.None));
    }

    [Fact]
    public async Task RotateRefreshTokenAsync_ConcurrentRotationHasExactlyOneWinner()
    {
        const ulong userId = 42;

        using var scope = _identityDatabaseFixture.CreateScope();
        var loginUserRepository = scope.ServiceProvider.GetRequiredService<ILoginUserRepository>();
        var authSessionRepository = scope.ServiceProvider.GetRequiredService<IAuthSessionRepository>();

        await loginUserRepository.SynchronizeAsync(
            new DiscordLoginIdentity(
                new DiscordLoginUser(userId, "session-fixture", null, null),
                Array.Empty<DiscordLoginGuild>()),
            CancellationToken.None);

        var sessionId = Guid.NewGuid();
        var expiration = DateTimeOffset.UtcNow.AddDays(30);

        await authSessionRepository.CreateAsync(sessionId, userId, "old-hash", expiration, CancellationToken.None);

        var firstRotation = authSessionRepository.RotateRefreshTokenAsync(
            sessionId,
            "old-hash",
            "first-hash",
            expiration,
            CancellationToken.None);

        var secondRotation = authSessionRepository.RotateRefreshTokenAsync(
            sessionId,
            "old-hash",
            "second-hash",
            expiration,
            CancellationToken.None);

        var results = await Task.WhenAll(firstRotation, secondRotation);

        Assert.Single(results, result => result);

        var winningHash = results[0] ? "first-hash" : "second-hash";
        var losingHash = results[0] ? "second-hash" : "first-hash";
        var storedSession = await authSessionRepository.GetByRefreshTokenHashAsync(winningHash, CancellationToken.None);

        Assert.NotNull(storedSession);
        Assert.Equal(sessionId, storedSession.SessionId);
        Assert.Equal(userId, storedSession.DiscordUserId);
        Assert.Null(await authSessionRepository.GetByRefreshTokenHashAsync("old-hash", CancellationToken.None));
        Assert.Null(await authSessionRepository.GetByRefreshTokenHashAsync(losingHash, CancellationToken.None));

        await authSessionRepository.RevokeAsync(sessionId, CancellationToken.None);

        Assert.False(await authSessionRepository.RotateRefreshTokenAsync(
            sessionId,
            winningHash,
            "revoked-hash",
            expiration,
            CancellationToken.None));
    }

    [Fact]
    public async Task RuntimeRole_CannotCreateTablesOrConnectToLegacyDatabase()
    {
        await using var runtimeConnection = new NpgsqlConnection(_identityDatabaseFixture.RuntimeConnectionString);

        await runtimeConnection.OpenAsync();

        await using var ddlCommand = new NpgsqlCommand("CREATE TABLE forbidden_fixture (id integer)", runtimeConnection);

        var ddlFailure = await Assert.ThrowsAsync<PostgresException>(() => ddlCommand.ExecuteNonQueryAsync());

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ddlFailure.SqlState);

        var legacyConnectionString = new NpgsqlConnectionStringBuilder(_identityDatabaseFixture.RuntimeConnectionString)
        {
            Database = "identity_legacy_fixture"
        }.ConnectionString;

        await using var legacyConnection = new NpgsqlConnection(legacyConnectionString);

        var connectionFailure = await Assert.ThrowsAsync<PostgresException>(() => legacyConnection.OpenAsync());

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, connectionFailure.SqlState);
    }
}
