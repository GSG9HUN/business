using DC_bot.Db;
using DC_bot.Entities.MobileApps;
using DC_bot.Repositories.MobileApps;
using Microsoft.EntityFrameworkCore;
using Moq;
using Testcontainers.PostgreSql;

namespace DC_bot_tests.IntegrationTests.Persistence;

/// <summary>
/// Verifies the existing atomic refresh rotation through the new Identity storage port.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AuthSessionRotationIntegrationTests
{
    [Fact]
    public async Task RotateRefreshTokenAsync_ConcurrentRequests_OnlyOneSucceeds()
    {
        const ulong userId = 42;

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

        dbContext.MobileAppUsers.Add(new MobileAppUserEntity
        {
            DiscordUserId = userId,
            Username = "rotation-fixture",
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastLoginAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync();

        var authSessionRepository = new LegacyAuthSessionRepository(new MobileAppSessionRepository(dbContextFactory.Object));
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

        var revokedSession = await authSessionRepository.GetByRefreshTokenHashAsync(winningHash, CancellationToken.None);

        Assert.NotNull(revokedSession);
        Assert.NotNull(revokedSession.RevokedAtUtc);
        Assert.False(await authSessionRepository.RotateRefreshTokenAsync(
            sessionId,
            winningHash,
            "after-revocation",
            expiration,
            CancellationToken.None));
    }
}
