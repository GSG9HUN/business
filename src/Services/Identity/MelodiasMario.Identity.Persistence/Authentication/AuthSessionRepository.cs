using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Authentication;

/// <summary>
/// Stores hashed refresh sessions in the Identity database. Rotation is a conditional SQL update.
/// </summary>
public sealed class AuthSessionRepository : IAuthSessionRepository
{
    private readonly IDbContextFactory<IdentityDbContext> _dbContextFactory;

    public AuthSessionRepository(IDbContextFactory<IdentityDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task CreateAsync(
        Guid sessionId,
        ulong discordUserId,
        string refreshTokenHash,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var session = new MobileAppSessionEntity
        {
            SessionId = sessionId,
            DiscordUserId = discordUserId,
            RefreshTokenHash = refreshTokenHash,
            CreatedAtUtc = now,
            LastRefreshedAtUtc = now,
            RefreshTokenExpiresAtUtc = expiresAtUtc
        };

        dbContext.MobileAppSessions.Add(session);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<StoredAuthSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.MobileAppSessions.AsNoTracking()
            .Where(session => session.RefreshTokenHash == refreshTokenHash)
            .Select(session => new StoredAuthSession(
                session.SessionId,
                session.DiscordUserId,
                session.RefreshTokenExpiresAtUtc,
                session.RevokedAtUtc
            ))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> RotateRefreshTokenAsync(
        Guid sessionId,
        string currentRefreshTokenHash,
        string newRefreshTokenHash,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var affectedRows = await dbContext.MobileAppSessions
            .Where(session => session.SessionId == sessionId
                && session.RefreshTokenHash == currentRefreshTokenHash
                && session.RevokedAtUtc == null
                && session.RefreshTokenExpiresAtUtc > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.RefreshTokenHash, newRefreshTokenHash)
                .SetProperty(session => session.RefreshTokenExpiresAtUtc, expiresAtUtc)
                .SetProperty(session => session.LastRefreshedAtUtc, now),
                cancellationToken);

        return affectedRows == 1;
    }

    public async Task RevokeAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var session = await dbContext.MobileAppSessions
            .FirstAsync(session => session.SessionId == sessionId, cancellationToken);

        session.RevokedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
