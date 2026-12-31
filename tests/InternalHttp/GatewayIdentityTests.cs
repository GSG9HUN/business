using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.MobileGateway.Clients.Models;
using Microsoft.AspNetCore.TestHost;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayIdentityTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TicketExchangePreservesSessionAndRejectsInvalidTickets(bool valid)
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("/internal/v1/identity/auth/exchange", request.RequestUri!.AbsolutePath);
            Assert.Equal("ticket", Body(request).GetProperty("value").GetString());
            return Reply(new
            {
                value = valid ? new AuthSession("access", "refresh", 900, 123456) : null
            });
        });
        using var http = app.GetTestClient();
        using var response = await http.PostAsJsonAsync("/api/auth/exchange", new
        {
            ticket = "ticket"
        });
        if (!valid)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            return;
        }

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("access", body.GetProperty("accessToken").GetString());
        Assert.Equal("refresh", body.GetProperty("refreshToken").GetString());
        Assert.Equal(900, body.GetProperty("expiresInSeconds").GetInt32());
        Assert.Equal(123456, body.GetProperty("expiresAtMillis").GetInt64());
    }

    [Fact]
    public async Task CurrentProfileKeepsStringSnowflakeAndDisplayNameFallback()
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("/internal/v1/identity/me", request.RequestUri!.AbsolutePath);
            return Reply(new
            {
                value = new UserProfile(ulong.MaxValue, "fixture", null, "a_hash", default, default)
            });
        });
        using var http = Authorized(app, ulong.MaxValue);
        var profile = await http.GetFromJsonAsync<JsonElement>("/api/profile/me");
        Assert.Equal("18446744073709551615", profile.GetProperty("discordUserId").GetString());
        Assert.Equal("fixture", profile.GetProperty("displayName").GetString());
        Assert.Equal("https://cdn.discordapp.com/avatars/18446744073709551615/a_hash.gif?size=128", profile.GetProperty("avatarUrl").GetString());
        Assert.True(profile.GetProperty("isActive").GetBoolean());
        Assert.True(profile.GetProperty("isDiscordConnected").GetBoolean());
    }

    [Fact]
    public async Task MissingProfileReturnsNotFoundWithoutWritingSettings()
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("/internal/v1/identity/profile", request.RequestUri!.AbsolutePath);
            return Reply(new
            {
                value = (object?)null
            });
        });
        using var http = Authorized(app);
        using var response = await http.GetAsync("/api/profile");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("en", "invalid", ProfileSettingsUpdateStatus.InvalidTheme, "Invalid theme value. Allowed values: dark, light, system.")]
    [InlineData("invalid", "dark", ProfileSettingsUpdateStatus.InvalidLanguage, "Invalid language code. Allowed values: en, hu.")]
    public async Task InvalidSettingsKeepPublicError(string languageCode, string theme, ProfileSettingsUpdateStatus status, string message)
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("/internal/v1/identity/settings", request.RequestUri!.AbsolutePath);
            var patch = Body(request);
            Assert.Equal(languageCode, patch.GetProperty("languageCode").GetString());
            Assert.Equal(theme, patch.GetProperty("theme").GetString());
            return Reply(new
            {
                value = new ProfileSettingsUpdateResult(status, null)
            });
        });
        using var http = Authorized(app);
        using var response = await http.PatchAsJsonAsync("/api/profile/settings", new
        {
            languageCode,
            theme
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(message, error.GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task MembershipsKeepRolesIconsAndMissingPresenceDefaults()
    {
        await using var app = await StartAsync(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/internal/v1/identity/guilds")
            {
                GuildMembership[] value =
                [
                    new(123, "first", "a_icon", 8, false, default),
                    new(456, "second", null, 0, false, default)
                ];
                return Reply(new
                {
                    value
                });
            }

            Assert.Equal("/internal/v1/playback/views/read/presence", request.RequestUri.AbsolutePath);
            Assert.Equal(new ulong[] { 123, 456 }, Body(request).GetProperty("guildIds").Deserialize<ulong[]>());
            return Reply(new Dictionary<string, object>());
        });
        using var http = Authorized(app);
        var guilds = await http.GetFromJsonAsync<JsonElement>("/api/guilds");
        Assert.Equal(new ulong[] { 123, 456 }, guilds.EnumerateArray().Select(g => g.GetProperty("guildId").GetUInt64()));
        Assert.Equal("Admin", guilds[0].GetProperty("accessLevel").GetString());
        Assert.Equal("Member", guilds[1].GetProperty("accessLevel").GetString());
        Assert.Equal("https://cdn.discordapp.com/icons/123/a_icon.gif?size=128", guilds[0].GetProperty("iconUrl").GetString());
        Assert.Null(guilds[1].GetProperty("iconUrl").GetString());
        var presence = guilds[0].GetProperty("botStatus");
        Assert.False(presence.GetProperty("isConnectedToVoice").GetBoolean());
        Assert.Null(presence.GetProperty("connectedVoiceChannelName").GetString());
        Assert.Equal(0, presence.GetProperty("connectedVoiceUserCount").GetInt32());
    }

    [Fact]
    public async Task InactivePremiumNeverReadsBotPresence()
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("/internal/v1/identity/guilds/detail", request.RequestUri!.AbsolutePath);
            return Reply(new
            {
                value = new GuildLookupResult(GuildAccessStatus.PremiumRequired, null)
            });
        });
        using var http = Authorized(app);
        using var response = await http.GetAsync("/api/guilds/123");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    private static JsonElement Body(HttpRequestMessage request) =>
        request.Content!.ReadFromJsonAsync<JsonElement>().GetAwaiter().GetResult();
}
