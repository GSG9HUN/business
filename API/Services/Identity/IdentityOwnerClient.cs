using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.Models;
using MelodiasMario.Identity.Core.Users.UseCases;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;

namespace API.Services.Identity;

/// <summary>Calls one authoritative owner. Never retries or falls back after an ambiguous write.</summary>
internal sealed class IdentityOwnerClient :
    IRequesterNameReader,
    IStartDiscordLoginUseCase,
    ICompleteDiscordLoginUseCase,
    IExchangeAuthTicketUseCase,
    IRefreshSessionUseCase,
    ILogoutUseCase,
    IGetCurrentUserUseCase,
    IGetProfileUseCase,
    IUpdateProfileSettingsUseCase,
    IGetGuildsUseCase,
    IGetGuildUseCase,
    ICheckGuildAccessUseCase
{
    private readonly HttpClient _httpClient;
    private readonly InternalClientSettings _identitySettings;
    private readonly IdentityProjectionWorker _identityProjectionWorker;

    public IdentityOwnerClient(
        HttpClient httpClient,
        InternalClientSettings identitySettings,
        IdentityProjectionWorker identityProjectionWorker)
    {
        _identityProjectionWorker = identityProjectionWorker;
        _httpClient = httpClient;
        _identitySettings = identitySettings;
    }

    Task<IReadOnlyDictionary<ulong, string>> IRequesterNameReader.GetNamesAsync(
        ulong[] userIds, CancellationToken cancellationToken) =>
        SendAsync<IReadOnlyDictionary<ulong, string>>("requester-names", new RequesterNamesRequest(userIds),
            null, null, cancellationToken);

    async Task<string> IStartDiscordLoginUseCase.ExecuteAsync(CancellationToken cancellationToken)
    {
        return await SendAsync<string>("auth/start", null, null, null, cancellationToken);
    }

    async Task<string?> ICompleteDiscordLoginUseCase.ExecuteAsync(
        string code,
        string state,
        CancellationToken cancellationToken)
    {
        var ticket = await SendAsync<string?>("auth/callback", new LoginCallback(code, state), null, null, cancellationToken);

        if (ticket is not null)
        {
            // Install new realtime FK targets before the mobile client can exchange its ticket.
            await _identityProjectionWorker.RefreshAsync(cancellationToken);
        }

        return ticket;
    }

    async Task<AuthSession?> IExchangeAuthTicketUseCase.ExecuteAsync(string ticket, CancellationToken cancellationToken)
    {
        return await SendAsync<AuthSession?>("auth/exchange", new SessionCredential(ticket), null, null, cancellationToken);
    }

    async Task<AuthSession?> IRefreshSessionUseCase.ExecuteAsync(string refreshToken, CancellationToken cancellationToken)
    {
        return await SendAsync<AuthSession?>("auth/refresh", new SessionCredential(refreshToken), null, null, cancellationToken);
    }

    async Task ILogoutUseCase.ExecuteAsync(string refreshToken, CancellationToken cancellationToken)
    {
        await SendAsync<bool>("auth/logout", new SessionCredential(refreshToken), null, null, cancellationToken);
    }

    async Task<UserProfile?> IGetCurrentUserUseCase.ExecuteAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        return await SendAsync<UserProfile?>("me", null, null, discordUserId, cancellationToken);
    }

    async Task<ProfileDetails?> IGetProfileUseCase.ExecuteAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        return await SendAsync<ProfileDetails?>("profile", null, null, discordUserId, cancellationToken);
    }

    async Task<ProfileSettingsUpdateResult> IUpdateProfileSettingsUseCase.ExecuteAsync(
        ulong discordUserId,
        ProfileSettingsPatch patch,
        CancellationToken cancellationToken)
    {
        return await SendAsync<ProfileSettingsUpdateResult>("settings", patch, null, discordUserId, cancellationToken);
    }

    async Task<IReadOnlyList<GuildMembership>> IGetGuildsUseCase.ExecuteAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        return await SendAsync<IReadOnlyList<GuildMembership>>("guilds", null, null, discordUserId, cancellationToken);
    }

    async Task<GuildLookupResult> IGetGuildUseCase.ExecuteAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        return await SendAsync<GuildLookupResult>("guilds/detail", null, new InternalActor(discordUserId, guildId), null, cancellationToken);
    }

    async Task<GuildAccessStatus> ICheckGuildAccessUseCase.ExecuteAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        return await SendAsync<GuildAccessStatus>("guilds/access", null, new InternalActor(discordUserId, guildId), null, cancellationToken);
    }

    private async Task<T> SendAsync<T>(
        string operation,
        object? payload,
        InternalActor? actor,
        ulong? subject,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/internal/v1/identity/" + operation);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _identitySettings.CreateToken(actor, subject));

        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload);
        }

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var reply = await response.Content.ReadFromJsonAsync<IdentityReply<T>>(cancellationToken);

            if (reply is null)
            {
                throw new JsonException("Missing Identity response.");
            }

            return reply.Value;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IdentityUnavailableException(StatusCodes.Status504GatewayTimeout);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException or NotSupportedException)
        {
            throw new IdentityUnavailableException(StatusCodes.Status502BadGateway);
        }
    }
}
