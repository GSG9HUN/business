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

        var options = new DbContextOptionsBuilder<BotDbContext>()
            .UseNpgsql(postgres.GetConnectionString())
            .Options;

        var factory = new Mock<IDbContextFactory<BotDbContext>>();

        factory.Setup(item => item.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new BotDbContext(options));

        await using var dbContext = new BotDbContext(options);

        await dbContext.Database.EnsureCreatedAsync();

        dbContext.MobileAppUsers.Add(new MobileAppUserEntity
        {
            DiscordUserId = userId,
            Username = "rotation-fixture",
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastLoginAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync();

        var repository = new LegacyAuthSessionRepository(new MobileAppSessionRepository(factory.Object));
        var sessionId = Guid.NewGuid();
        var expiration = DateTimeOffset.UtcNow.AddDays(30);

        await repository.CreateAsync(sessionId, userId, "old-hash", expiration, CancellationToken.None);

        var firstRotation = repository.RotateRefreshTokenAsync(
            sessionId,
            "old-hash",
            "first-hash",
            expiration,
            CancellationToken.None);

        var secondRotation = repository.RotateRefreshTokenAsync(
            sessionId,
            "old-hash",
            "second-hash",
            expiration,
            CancellationToken.None);

        var results = await Task.WhenAll(firstRotation, secondRotation);

        Assert.Single(results.Where(result => result));

        var winningHash = results[0] ? "first-hash" : "second-hash";
        var losingHash = results[0] ? "second-hash" : "first-hash";
        var storedSession = await repository.GetByRefreshTokenHashAsync(winningHash, CancellationToken.None);

        Assert.NotNull(storedSession);
        Assert.Equal(sessionId, storedSession.SessionId);
        Assert.Equal(userId, storedSession.DiscordUserId);
        Assert.Null(await repository.GetByRefreshTokenHashAsync("old-hash", CancellationToken.None));
        Assert.Null(await repository.GetByRefreshTokenHashAsync(losingHash, CancellationToken.None));

        await repository.RevokeAsync(sessionId, CancellationToken.None);

        var revokedSession = await repository.GetByRefreshTokenHashAsync(winningHash, CancellationToken.None);

        Assert.NotNull(revokedSession);
        Assert.NotNull(revokedSession.RevokedAtUtc);
        Assert.False(await repository.RotateRefreshTokenAsync(
            sessionId,
            winningHash,
            "after-revocation",
            expiration,
            CancellationToken.None));
    }
}
