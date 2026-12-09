using System.Net;
using System.Net.Http.Headers;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Core.Playlists;

namespace MelodiasMario.Playlists.Api.Security;

/// <summary>Playback authorizes Discord membership live. Mobile requests also require Identity membership and premium.</summary>
internal sealed class IdentityPlaylistAdmission(
    IHttpContextAccessor httpContextAccessor,
    IHttpClientFactory httpClientFactory,
    InternalClientSettings settings,
    TimeSpan admissionLifetime) : IPlaylistAdmission
{
    private PlaylistAdmission? _current;
    private ulong _guildId;

    public async Task<PlaylistAdmission> GetAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var caller = httpContextAccessor.HttpContext?.User;

        if (caller is null || !InternalAuthentication.HasDelegatedGuild(caller, guildId)
            || !ulong.TryParse(caller.FindFirst("actor_id")?.Value, out var userId)
            || caller.FindFirst("iss")?.Value is not ("playback" or "mobile-gateway"))
        {
            throw new PlaylistAdmissionException(403);
        }

        var now = DateTimeOffset.UtcNow;

        if (_current is not null && _guildId == guildId && _current.ValidUntilUtc > now)
        {
            return _current;
        }

        var address = new Uri(settings.BaseAddress, $"/internal/v1/identity/playlists/{guildId}/access");
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(new InternalActor(userId, guildId)));
        using var client = httpClientFactory.CreateClient("playlist-identity");
        using var response = await client.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new PlaylistAdmissionException(404);
        }

        response.EnsureSuccessStatusCode();
        var grant = await response.Content.ReadFromJsonAsync<PlaylistAccessReply>(cancellationToken);

        if (grant is null || grant.GuildId != guildId || grant.UserId != userId)
        {
            throw new PlaylistAdmissionException(503);
        }

        var deadline = grant.CheckedAtUtc + admissionLifetime;

        if (deadline > now + admissionLifetime)
        {
            deadline = now + admissionLifetime;
        }

        if (grant.IsPremium && grant.PremiumUntilUtc is { } expiry && expiry < deadline)
        {
            deadline = expiry;
        }

        if (deadline <= DateTimeOffset.UtcNow)
        {
            throw new PlaylistAdmissionException(503);
        }

        if (caller.HasClaim("iss", "mobile-gateway") && (!grant.IsMember || !grant.IsPremium))
        {
            throw new PlaylistAdmissionException(403);
        }

        _guildId = guildId;
        _current = new PlaylistAdmission(grant.IsPremium, deadline);
        return _current;
    }
}
