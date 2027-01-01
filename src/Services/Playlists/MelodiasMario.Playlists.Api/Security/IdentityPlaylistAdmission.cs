using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Core.Playlists;

namespace MelodiasMario.Playlists.Api.Security;

/// <summary>Extracts the delegated actor and the membership requirement from the authenticated caller.</summary>
internal sealed class IdentityPlaylistAdmission(
    IHttpContextAccessor httpContextAccessor,
    PlaylistAccessService playlistAccessService
) : IPlaylistAdmission
{
    /// <inheritdoc />
    public Task<PlaylistAdmission> GetAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var caller = httpContextAccessor.HttpContext?.User;

        if (caller is null
            || !InternalAuthentication.HasDelegatedGuild(caller, guildId)
            || !ulong.TryParse(caller.FindFirst(InternalTokenIssuer.ActorClaim)?.Value, out var userId)
            || caller.FindFirst(JwtRegisteredClaimNames.Iss)?.Value is not (InternalServiceNames.Playback
                or InternalServiceNames.MobileGateway
                or InternalServiceNames.MobilePlayback))
        {
            throw new PlaylistAdmissionException(StatusCodes.Status403Forbidden);
        }

        var requireMembership = !caller.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.Playback);
        return playlistAccessService.CheckAsync(guildId, userId, requireMembership, cancellationToken);
    }
}
