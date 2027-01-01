using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.Identity.Contracts.Constants;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>Forwards authentication, profile and guild requests to Identity.</summary>
public sealed class IdentityClient(IHttpClientFactory factory, IConfiguration configuration)
{
    private readonly InternalClientSettings settings = InternalClientSettings.Read(
        configuration,
        InternalServiceNames.MobileGateway,
        InternalServiceNames.Identity
    );

    public async Task<GuildMembership?> GetGuildForUserAsync(ulong userId, ulong guildId, CancellationToken ct)
    {
        var result = await GetGuildAsync(userId, guildId, ct);
        return result.Status == GuildAccessStatus.Allowed && result.Membership?.GuildId == guildId ? result.Membership : null;
    }

    public Task<IReadOnlyDictionary<ulong, string>> GetNamesAsync(
        ulong[] userIds, CancellationToken cancellationToken) =>
        SendAsync<IReadOnlyDictionary<ulong, string>>(IdentityRoutes.RequesterNames, new RequesterNamesRequest(userIds),
            null, null, cancellationToken);

    public async Task<string> StartDiscordLoginAsync(CancellationToken cancellationToken)
    {
        return await SendAsync<string>(IdentityRoutes.Start, null, null, null, cancellationToken);
    }

    public async Task<string?> CompleteDiscordLoginAsync(
        string code,
        string state,
        CancellationToken cancellationToken)
    {
        return await SendAsync<string?>(IdentityRoutes.Callback, new LoginCallback(code, state), null, null, cancellationToken);
    }

    public async Task<AuthSession?> ExchangeAuthTicketAsync(string ticket, CancellationToken cancellationToken)
    {
        return await SendAsync<AuthSession?>(IdentityRoutes.Exchange, new SessionCredential(ticket), null, null, cancellationToken);
    }

    public async Task<AuthSession?> RefreshSessionAsync(string refreshToken, CancellationToken cancellationToken)
    {
        return await SendAsync<AuthSession?>(IdentityRoutes.Refresh, new SessionCredential(refreshToken), null, null, cancellationToken);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        await SendAsync<bool>(IdentityRoutes.Logout, new SessionCredential(refreshToken), null, null, cancellationToken);
    }

    public async Task<UserProfile?> GetCurrentUserAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        return await SendAsync<UserProfile?>(IdentityRoutes.CurrentUser, null, null, discordUserId, cancellationToken);
    }

    public async Task<ProfileDetails?> GetProfileAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        return await SendAsync<ProfileDetails?>(IdentityRoutes.Profile, null, null, discordUserId, cancellationToken);
    }

    public async Task<ProfileSettingsUpdateResult> UpdateProfileSettingsAsync(
        ulong discordUserId,
        ProfileSettingsPatch patch,
        CancellationToken cancellationToken)
    {
        return await SendAsync<ProfileSettingsUpdateResult>(IdentityRoutes.Settings, patch, null, discordUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<GuildMembership>> GetGuildsAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        return await SendAsync<IReadOnlyList<GuildMembership>>(IdentityRoutes.Guilds, null, null, discordUserId, cancellationToken);
    }

    public async Task<GuildLookupResult> GetGuildAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        var detail = await SendAsync<GuildLookupResult>(
            IdentityRoutes.GuildDetail,
            null,
            new InternalActor(discordUserId, guildId),
            null,
            cancellationToken
        );
        if (detail is null || !Enum.IsDefined(detail.Status)
            || (detail.Status == GuildAccessStatus.Allowed && detail.Membership?.GuildId != guildId))
        {
            throw new JsonException("Invalid Identity guild.");
        }
        return detail;
    }

    public async Task<GuildAccessStatus> CheckGuildAccessAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        var status = await SendAsync<GuildAccessStatus>(
            IdentityRoutes.GuildAccess,
            null,
            new InternalActor(discordUserId, guildId),
            null,
            cancellationToken
        );
        return Enum.IsDefined(status) ? status : throw new JsonException("Invalid Identity decision.");
    }

    private async Task<T> SendAsync<T>(
        string operation,
        object? payload,
        InternalActor? actor,
        ulong? subject,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(settings.BaseAddress, IdentityRoutes.Root + operation));
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken(actor, subject)
        );

        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload);
        }

        using var client = factory.CreateClient(InternalServiceNames.Identity);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var reply = await response.Content.ReadFromJsonAsync<IdentityReply<T>>(cancellationToken);
        return reply is null ? throw new JsonException("Missing Identity response.") : reply.Value;
    }
}
