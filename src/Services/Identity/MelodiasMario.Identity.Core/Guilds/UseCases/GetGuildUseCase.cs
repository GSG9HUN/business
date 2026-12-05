using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>
/// Resolves a visible guild, then applies the same membership and premium gate as other operations.
/// </summary>
public sealed class GetGuildUseCase
{
    private readonly IGuildAccessRepository _repository;
    private readonly CheckGuildAccessUseCase _checkGuildAccess;

    public GetGuildUseCase(
        IGuildAccessRepository repository,
        CheckGuildAccessUseCase checkGuildAccess)
    {
        _repository = repository;
        _checkGuildAccess = checkGuildAccess;
    }

    public async Task<GuildLookupResult> ExecuteAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        var membership = await _repository.GetGuildForUserAsync(
            discordUserId,
            guildId,
            cancellationToken);

        if (membership is null)
        {
            return new GuildLookupResult(GuildAccessStatus.NotFound, null);
        }

        var access = await _checkGuildAccess.ExecuteAsync(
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
