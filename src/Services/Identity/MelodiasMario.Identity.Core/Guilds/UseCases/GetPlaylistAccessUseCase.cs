using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>Evaluates playlist entitlement at the instant immediately preceding the membership read.</summary>
public sealed class GetPlaylistAccessUseCase(IPlaylistAccessReader playlistAccessReader, TimeProvider timeProvider)
{
    /// <summary>Returns no observation for a missing guild. Expiration at the observation instant denies premium.</summary>
    public async Task<PlaylistAccess?> ExecuteAsync(ulong guildId, ulong userId, CancellationToken cancellationToken)
    {
        var observed = timeProvider.GetUtcNow();
        var access = await playlistAccessReader.ReadPlaylistAccessAsync(guildId, userId, cancellationToken);

        if (access is not { } grant)
        {
            return null;
        }

        var premium = grant.Premium && (grant.Until is null || grant.Until > observed);

        return new PlaylistAccess(premium, grant.Member, observed, grant.Until);
    }
}
