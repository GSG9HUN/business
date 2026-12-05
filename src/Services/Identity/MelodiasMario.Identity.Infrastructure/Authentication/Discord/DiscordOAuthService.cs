using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Infrastructure.Authentication.Discord.Responses;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Identity.Infrastructure.Authentication.Discord;

/// <summary>
/// Exchanges authorization codes and retrieves profile and guild metadata from Discord.
/// </summary>
public sealed class DiscordOAuthService : IDiscordOAuthProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;
    private readonly IOptions<DiscordOAuthOptions> _discordOAuthOptions;

    public DiscordOAuthService(HttpClient httpClient, IOptions<DiscordOAuthOptions> discordOAuthOptions)
    {
        _httpClient = httpClient;
        _discordOAuthOptions = discordOAuthOptions;
    }

    public string CreateAuthorizeUrl(string state)
    {
        var discordOAuthOptions = _discordOAuthOptions.Value;
        var redirectUri = Uri.EscapeDataString(discordOAuthOptions.RedirectUri);
        var scope = Uri.EscapeDataString("identify guilds");
        var encodedState = Uri.EscapeDataString(state);

        return "https://discord.com/oauth2/authorize"
            + $"?client_id={discordOAuthOptions.ClientId}"
            + $"&redirect_uri={redirectUri}"
            + "&response_type=code"
            + $"&scope={scope}"
            + $"&state={encodedState}";
    }

    public async Task<DiscordLoginIdentity> GetIdentityAsync(
        string code,
        CancellationToken cancellationToken)
    {
        var token = await ExchangeCodeAsync(code, cancellationToken);
        var user = await GetAsync<DiscordUserResponse>(
            "https://discord.com/api/users/@me",
            token.AccessToken,
            cancellationToken);

        var guilds = await GetAsync<IReadOnlyList<DiscordGuildResponse>>(
            "https://discord.com/api/users/@me/guilds",
            token.AccessToken,
            cancellationToken);

        var loginUser = new DiscordLoginUser(
            ulong.Parse(user.Id),
            user.Username,
            user.GlobalName,
            user.Avatar);

        var loginGuilds = guilds.Select(guild => new DiscordLoginGuild(
            ulong.Parse(guild.Id),
            guild.Name,
            guild.Icon,
            guild.Permissions,
            guild.Owner))
            .ToArray();

        return new DiscordLoginIdentity(loginUser, loginGuilds);
    }

    private async Task<DiscordTokenResponse> ExchangeCodeAsync(
        string code,
        CancellationToken cancellationToken)
    {
        var discordOAuthOptions = _discordOAuthOptions.Value;
        var body = new Dictionary<string, string>
        {
            ["client_id"] = discordOAuthOptions.ClientId,
            ["client_secret"] = discordOAuthOptions.ClientSecret,
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = discordOAuthOptions.RedirectUri
        };

        using var content = new FormUrlEncodedContent(body);
        using var response = await _httpClient.PostAsync(
            "https://discord.com/api/oauth2/token",
            content,
            cancellationToken);

        return await ReadResponseAsync<DiscordTokenResponse>(response, cancellationToken);
    }

    private async Task<T> GetAsync<T>(
        string address,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, address);

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        return await ReadResponseAsync<T>(response, cancellationToken);
    }

    private static async Task<T> ReadResponseAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        return JsonSerializer.Deserialize<T>(json, JsonOptions)!;
    }
}
