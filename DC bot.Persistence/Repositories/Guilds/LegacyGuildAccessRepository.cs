using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;

namespace DC_bot.Repositories.Guilds;

/// <summary>
/// Bridges existing membership and premium storage until the Identity database is ready.
/// </summary>
public sealed class LegacyGuildAccessRepository : IGuildAccessRepository
{
    private readonly IMobileAppUserRepository _mobileAppUserRepository;
    private readonly Func<IGuildRepository> _resolveGuildRepository;

    public LegacyGuildAccessRepository(
        IMobileAppUserRepository mobileAppUserRepository,
        Func<IGuildRepository> resolveGuildRepository)
    {
        _mobileAppUserRepository = mobileAppUserRepository;
        _resolveGuildRepository = resolveGuildRepository;
    }

    public Task<IReadOnlyList<GuildMembership>> GetGuildsForUserAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        return _mobileAppUserRepository.GetGuildsForUserAsync(discordUserId, cancellationToken);
    }

    public Task<GuildMembership?> GetGuildForUserAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        return _mobileAppUserRepository.GetGuildForUserAsync(discordUserId, guildId, cancellationToken);
    }

    public Task<bool> HasGuildAccessAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        return _mobileAppUserRepository.HasGuildAccessAsync(discordUserId, guildId, cancellationToken);
    }

    public Task<bool> IsPremiumAsync(ulong guildId, CancellationToken cancellationToken)
    {
        // Legacy callers resolve premium storage only after membership has been accepted.
        return _resolveGuildRepository().IsPremiumAsync(guildId, cancellationToken);
    }
}
