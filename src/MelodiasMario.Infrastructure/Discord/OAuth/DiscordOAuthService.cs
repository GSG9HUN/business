using System.Text.Json;
using API.Services.Auth.Discord.Response;
using MelodiasMario.Application.Authentication.Models;
using MelodiasMario.Application.Authentication.Ports;
using MelodiasMario.Interface.Service.Persistence.Models.MobileApps;
using Microsoft.Extensions.Options;

namespace API.Services.Auth;

/// <summary>
/// Uses a factory-managed HTTP client to exchange Discord OAuth codes and read user and guild data.
/// </summary>
/// <param name="httpClient">The HTTP client managed by the dependency-injection HTTP client factory.</param>
/// <param name="options">The injected typed configuration for this component.</param>
public sealed class DiscordOAuthService(HttpClient httpClient, IOptions<DiscordOAuthOptions> options) : IDiscordOAuthProvider
{
    private const string AuthorizationEndpoint = "https://discord.com/oauth2/authorize";
    private const string TokenEndpoint = "https://discord.com/api/oauth2/token";
    private const string UserEndpoint = "https://discord.com/api/users/@me";
    private const string GuildsEndpoint = "https://discord.com/api/users/@me/guilds";
    private const string OAuthScopes = "identify guilds";
    private const string BearerScheme = "Bearer";
    private const string ClientIdField = "client_id";
    private const string ClientSecretField = "client_secret";
    private const string GrantTypeField = "grant_type";
    private const string AuthorizationCodeGrant = "authorization_code";
    private const string CodeField = "code";
    private const string RedirectUriField = "redirect_uri";
    private const string ResponseTypeField = "response_type";
    private const string ScopeField = "scope";
    private const string StateField = "state";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Builds the Discord OAuth authorization URL with identify and guilds scopes and the supplied state.
    /// </summary>
    /// <param name="state">The state value for this operation.</param>
    /// <returns>The computed create authorize url result.</returns>
    public string CreateAuthorizeUrl(string state)
    {
        var clientId = options.Value.ClientId;
        var redirectUri = Uri.EscapeDataString(options.Value.RedirectUri);
        var scope = Uri.EscapeDataString(OAuthScopes);
        return AuthorizationEndpoint
            + $"?{ClientIdField}={clientId}"
            + $"&{RedirectUriField}={redirectUri}"
            + $"&{ResponseTypeField}={CodeField}"
            + $"&{ScopeField}={scope}"
            + $"&{StateField}={Uri.EscapeDataString(state)}";
    }

    /// <summary>
    /// Exchanges a Discord authorization code for OAuth tokens using the configured redirect URI.
    /// </summary>
    /// <param name="code">The code value for this operation.</param>
    /// <param name="ct">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The computed exchange code result.</returns>
    public async Task<DiscordTokenResponse> ExchangeCodeAsync(string code, CancellationToken ct)
    {
        var body = new Dictionary<string, string>
        {
            [ClientIdField] = options.Value.ClientId,
            [ClientSecretField] = options.Value.ClientSecret,
            [GrantTypeField] = AuthorizationCodeGrant,
            [CodeField] = code,
            [RedirectUriField] = options.Value.RedirectUri
        };
        using var content = new FormUrlEncodedContent(body);
        using var response = await httpClient.PostAsync(TokenEndpoint, content, ct);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<DiscordTokenResponse>(json, JsonOptions)!;
    }

    /// <summary>
    /// Reads the Discord user represented by the OAuth bearer token.
    /// </summary>
    /// <param name="accessToken">The access token value for this operation.</param>
    /// <param name="ct">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The computed get current user result.</returns>
    public async Task<DiscordUserResponse> GetCurrentUserAsync(string accessToken, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, UserEndpoint);
        request.Headers.Authorization = new(BearerScheme, accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<DiscordUserResponse>(json, JsonOptions)!;
    }

    /// <summary>
    /// Reads the guild memberships visible to the Discord OAuth bearer token.
    /// </summary>
    /// <param name="accessToken">The access token value for this operation.</param>
    /// <param name="ct">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The computed get current user guilds result.</returns>
    public async Task<IReadOnlyList<DiscordGuildResponse>> GetCurrentUserGuildsAsync(string accessToken, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, GuildsEndpoint);
        request.Headers.Authorization = new(BearerScheme, accessToken);
        using var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<IReadOnlyList<DiscordGuildResponse>>(json, JsonOptions)!;
    }

    /// <inheritdoc />
    public async Task<DiscordLoginIdentity> ResolveCodeAsync(string code, CancellationToken cancellationToken)
    {
        var token = await ExchangeCodeAsync(code, cancellationToken);
        var user = await GetCurrentUserAsync(token.AccessToken, cancellationToken);
        var guilds = await GetCurrentUserGuildsAsync(token.AccessToken, cancellationToken);
        var identity = new MobileAppUserUpsertRecord(ulong.Parse(user.Id), user.Username, user.GlobalName, user.Avatar);
        var memberships = guilds.Select(guild => new DiscordLoginGuild(
            guild.Id,
            guild.Name,
            guild.Icon,
            guild.Permissions,
            guild.Owner
        ))
            .ToList();
        return new DiscordLoginIdentity(identity, memberships);
    }
}
