using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>
/// Resolves a visible guild, then applies the same membership and premium gate as other operations.
/// </summary>
public sealed class GetGuildUseCase : IGetGuildUseCase
{
    private readonly IGuildAccessRepository _guildAccessRepository;
    private readonly CheckGuildAccessUseCase _checkGuildAccessUseCase;

    public GetGuildUseCase(
        IGuildAccessRepository guildAccessRepository,
        CheckGuildAccessUseCase checkGuildAccessUseCase)
    {
        _guildAccessRepository = guildAccessRepository;
        _checkGuildAccessUseCase = checkGuildAccessUseCase;
    }

    public async Task<GuildLookupResult> ExecuteAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        var membership = await _guildAccessRepository.GetGuildForUserAsync(
            discordUserId,
            guildId,
            cancellationToken);

        if (membership is null)
        {
            return new GuildLookupResult(GuildAccessStatus.NotFound, null);
        }

        var access = await _checkGuildAccessUseCase.ExecuteAsync(
            discordUserId,
            guildId,
            cancellationToken);

        if (access != GuildAccessStatus.Allowed)
        {
            return new GuildLookupResult(access, null);
        }

        return new GuildLookupResult(GuildAccessStatus.Allowed, membership);
    }
}
