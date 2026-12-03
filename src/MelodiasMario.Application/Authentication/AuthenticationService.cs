using MelodiasMario.Application.Authentication.Models;
using MelodiasMario.Application.Authentication.Ports;
using MelodiasMario.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Interface.Service.Persistence.MobileAppUserSettings;
using MelodiasMario.Interface.Service.Persistence.Models.MobileApps;

namespace MelodiasMario.Application.Authentication;

/// <summary>Owns mobile login synchronization, session issuance, refresh rotation and revocation.</summary>
public sealed class AuthenticationService(
    IDiscordOAuthProvider discordOAuthProvider,
    IOAuthStateStore stateStore,
    IAuthTicketStore ticketStore,
    IAuthenticationTokenService tokenService,
    IMobileAppUserRepository userRepository,
    IMobileAppUserSettingsRepository settingsRepository,
    IMobileAppSessionRepository sessionRepository
)
{
    private const int RefreshTokenLifetimeDays = 30;

    /// <summary>Creates callback state and its Discord authorization URL.</summary>
    public string StartDiscordLogin()
    {
        return discordOAuthProvider.CreateAuthorizeUrl(stateStore.Create());
    }

    /// <summary>Consumes state, synchronizes identity and returns a login ticket; invalid state yields null.</summary>
    public async Task<string?> CompleteDiscordLoginAsync(string code, string state, CancellationToken cancellationToken)
    {
        if (!stateStore.Consume(state))
        {
            return null;
        }

        var identity = await discordOAuthProvider.ResolveCodeAsync(code, cancellationToken);
        var discordUserId = identity.User.DiscordUserId;
        await userRepository.UpsertUserAsync(identity.User, cancellationToken);
        await settingsRepository.EnsureExistsAsync(discordUserId, cancellationToken);
        var guilds = identity.Guilds.Select(guild => new MobileAppUserGuildUpsertRecord(
            ulong.Parse(guild.Id),
            guild.Name,
            guild.Icon,
            guild.Permissions,
            guild.Owner
        ))
            .ToList();
        await userRepository.SyncUserGuildsAsync(discordUserId, guilds, cancellationToken);
        return ticketStore.Create(discordUserId);
    }

    /// <summary>Consumes a login ticket and persists its new refresh session before issuing access.</summary>
    public async Task<AuthenticationSession?> ExchangeAsync(string ticket, CancellationToken cancellationToken)
    {
        if (!ticketStore.Consume(ticket, out var discordUserId))
        {
            return null;
        }

        var sessionId = Guid.NewGuid();
        var refreshToken = tokenService.CreateRefreshToken();
        var refreshTokenHash = tokenService.HashRefreshToken(refreshToken);
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(RefreshTokenLifetimeDays);
        var expiresAtMillis = GetAccessExpiryMillis();
        await sessionRepository.CreateAsync(sessionId, discordUserId, refreshTokenHash, refreshExpiresAt, cancellationToken);
        return CreateSession(sessionId, discordUserId, refreshToken, expiresAtMillis);
    }

    /// <summary>Rotates a valid stored refresh hash conditionally, preserving concurrent replay rejection.</summary>
    public async Task<AuthenticationSession?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var oldHash = tokenService.HashRefreshToken(refreshToken);
        var session = await sessionRepository.GetByRefreshTokenHashAsync(oldHash, cancellationToken);

        if (session is null
            || session.RevokedAtUtc is not null
            || session.RefreshTokenExpiresAtUtc <= DateTimeOffset.UtcNow
    )
        {
            return null;
        }

        var newRefreshToken = tokenService.CreateRefreshToken();
        var newHash = tokenService.HashRefreshToken(newRefreshToken);
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(RefreshTokenLifetimeDays);
        var expiresAtMillis = GetAccessExpiryMillis();
        var rotated = await sessionRepository.RotateRefreshTokenAsync(
            session.SessionId,
            oldHash,
            newHash,
            refreshExpiresAt,
            cancellationToken
        );

        if (!rotated)
        {
            return null;
        }

        return CreateSession(session.SessionId, session.DiscordUserId, newRefreshToken, expiresAtMillis);
    }

    /// <summary>Revokes the stored session for the supplied refresh token if it exists.</summary>
    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = tokenService.HashRefreshToken(refreshToken);
        var session = await sessionRepository.GetByRefreshTokenHashAsync(hash, cancellationToken);

        if (session is not null)
        {
            await sessionRepository.RevokeAsync(session.SessionId, cancellationToken);
        }
    }

    /// <summary>Computes client expiry metadata before the persistence operation, matching the existing flow.</summary>
    private long GetAccessExpiryMillis()
    {
        return DateTimeOffset.UtcNow.AddSeconds(tokenService.AccessTokenLifetimeSeconds)
            .ToUnixTimeMilliseconds();
    }

    /// <summary>Issues the access token only after session persistence succeeds.</summary>
    private AuthenticationSession CreateSession(Guid sessionId, ulong discordUserId, string refreshToken, long expiresAtMillis)
    {
        return new AuthenticationSession(
            tokenService.CreateAccessToken(sessionId, discordUserId),
            refreshToken,
            tokenService.AccessTokenLifetimeSeconds,
            expiresAtMillis
        );
    }
}
