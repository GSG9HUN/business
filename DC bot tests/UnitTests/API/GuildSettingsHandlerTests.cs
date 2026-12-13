using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using API.Handlers.GuildSettings;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using DC_bot.Service.BotControl;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Contracts.GuildSettings;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Playback.Internal;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DC_bot_tests.UnitTests.API;

[Trait("Category", "Unit")]
public sealed class GuildSettingsHandlerTests
{
    private readonly Mock<IMobileAppUserRepository> _users = new();
    private readonly Mock<IGuildDataRepository> _guilds = new();
    private readonly Mock<IGuildSettingsAccess> _discord = new();
    private readonly Mock<IBotControlCommandsRepository> _commands = new();
    private readonly Mock<IMusicSettingsRepository> _settings = new();
    private readonly Mock<IGuildPremiumAccess> _premium = new();
    private readonly DefaultHttpContext _context = new();

    public GuildSettingsHandlerTests()
    {
        _context.Items["guildId"] = 123UL;
        _context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "42")], "test"));
        _context.RequestServices = new ServiceCollection().AddSingleton(_guilds.Object).BuildServiceProvider();
        _users.Setup(u => u.HasGuildAccessAsync(42, 123, default)).ReturnsAsync(true);
        _guilds.Setup(g => g.IsPremiumAsync(123, default)).ReturnsAsync(true);
        _discord.Setup(d => d.ReadAsync(123, 42, default)).ReturnsAsync(new GuildSettingsAccess("test", true, [new("55", "DJ")]));
        _premium.Setup(p => p.IsPremiumAsync(123, 42, default)).ReturnsAsync(true);
    }

    private UpdateGuildSettingsUseCase Update => new(_discord.Object, _premium.Object, _settings.Object, new SkipVoting());

    private Task<IResult> PostAsync(GuildSettingsChange change) =>
        GuildSettingsHandlers.UpdateAsync(_context, change, _users.Object, _commands.Object, _discord.Object, default);

    [Fact]
    public async Task ReadPreservesStringIdsAndNoStore()
    {
        var voice = new Mock<IPersistentVoiceRepository>();
        voice.Setup(v => v.GetTwentyFourSevenSettingsAsync(123, default)).ReturnsAsync(new TwentyFourSevenSettingsRecord(true, 1, 2));
        _settings.Setup(s => s.GetAsync(123, default)).ReturnsAsync(new GuildMusicControlSettingsRecord(true, ulong.MaxValue));
        var result = await GuildSettingsHandlers.GetAsync(_context, _users.Object,
            new GetGuildSettingsUseCase(_discord.Object, voice.Object, _settings.Object), default);
        var response = Assert.IsType<Ok<GuildSettingsContract>>(result).Value!;
        Assert.Equal("no-store", _context.Response.Headers.CacheControl.ToString());
        Assert.True(response.Persistent && response.VoteSkip && response.CanManage);
        Assert.False(response.Autoplay);
        Assert.Equal("18446744073709551615", response.DjRoleId);
        Assert.Equal("55", Assert.Single(response.Roles).Id);
        Assert.Equal("test", response.GuildName);
    }

    [Theory]
    [InlineData("persistent", true, null)]
    [InlineData("voteSkip", false, null)]
    [InlineData("autoplay", true, null)]
    [InlineData("djRole", null, "55")]
    [InlineData("djRole", null, null)]
    public async Task AcceptedCommandsKeepTheDurableWireAndOnlyMutateAtExecution(string key, bool? enabled, string? role)
    {
        var change = new GuildSettingsChange(key, enabled, role);
        var payload = JsonSerializer.Serialize(change);
        _commands.Setup(c => c.EnqueueAsync(123, 42, "guild_settings", payload, default)).ReturnsAsync(
            new BotControlCommandRecord("id", 123, 42, "guild_settings", BotControlCommandState.Pending, payload, null,
                DateTimeOffset.UtcNow, null, null, null));
        var result = await PostAsync(change);
        Assert.Equal(202, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        _commands.VerifyAll();
        _settings.VerifyNoOtherCalls();
        bool? persistent = null;
        ulong? invalidated = null;
        var error = await Update.ExecuteAsync(123, 42, change, (value, _) =>
        {
            persistent = value;
            return Task.FromResult<string?>(null);
        }, guild => invalidated = guild, default);
        Assert.Null(error);
        Assert.Equal(key == "persistent" ? enabled : null, persistent);
        Assert.Equal(key == "autoplay" ? 123UL : (ulong?)null, invalidated);
        if (key == "voteSkip")
        {
            _settings.Verify(s => s.SetVoteSkipAsync(123, false, default), Times.Once);
        }
        if (key == "djRole")
        {
            ulong? expected = role is null ? null : 55UL;
            _settings.Verify(s => s.SetDjRoleAsync(123, expected, default), Times.Once);
        }
        if (key == "autoplay")
        {
            _settings.Verify(s => s.SetAutoplayAsync(123, true, default), Times.Once);
        }
        _settings.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("ManageGuildRequired")]
    [InlineData("UnknownGuildRole")]
    [InlineData("PremiumRequired")]
    [InlineData("GuildSettingsUnavailable")]
    public async Task RevocationAfterAdmissionRejectsTheWrite(string failure)
    {
        var change = new GuildSettingsChange("djRole", RoleId: "55");
        var admitted = await _discord.Object.ReadAsync(123, 42, default);
        Assert.Null(admitted.Validate(change));
        _discord.Setup(d => d.ReadAsync(123, 42, default)).ReturnsAsync(admitted with
        {
            CanManage = failure != "ManageGuildRequired",
            Roles = failure == "UnknownGuildRole" ? [] : admitted.Roles
        });
        if (failure == "PremiumRequired")
        {
            _premium.Setup(p => p.IsPremiumAsync(123, 42, default)).ReturnsAsync(false);
        }
        if (failure == "GuildSettingsUnavailable")
        {
            _premium.Setup(p => p.IsPremiumAsync(123, 42, default)).ThrowsAsync(new HttpRequestException());
        }

        Assert.Equal(failure, await Update.ExecuteAsync(123, 42, change, null, null, default));
        _settings.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InvalidAndUnauthorizedRequestsNeverEnqueue()
    {
        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(await PostAsync(new("djRole", true, "55"))).StatusCode);
        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(await PostAsync(new("djRole", RoleId: "123"))).StatusCode);
        _discord.Setup(d => d.ReadAsync(123, 42, default)).ReturnsAsync(new GuildSettingsAccess("x", false, []));
        Assert.IsType<ForbidHttpResult>(await PostAsync(new("autoplay", true)));
        _guilds.Setup(g => g.IsPremiumAsync(123, default)).ReturnsAsync(false);
        Assert.Equal(403, Assert.IsAssignableFrom<IStatusCodeHttpResult>(await PostAsync(new("voteSkip", false))).StatusCode);
        _commands.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RemotePremiumIsDelegatedForThisActorAndGuildWithNoLocalFallback()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalClients:identity:BaseAddress"] = "https://identity.invalid",
            ["InternalClients:identity:Key"] = Convert.ToBase64String(Enumerable.Range(1, 32).Select(value => (byte)value).ToArray())
        }).Build();
        using var provider = new ServiceCollection().AddHttpClient("IdentityLanguage")
            .ConfigurePrimaryHttpMessageHandler(() => new PremiumHandler()).Services.BuildServiceProvider();
        var premium = new GuildPremiumAccess(_guilds.Object, provider.GetRequiredService<IHttpClientFactory>(),
            InternalClientSettings.Read(configuration, "playback", "identity"));
        Assert.True(await premium.IsPremiumAsync(123, 42, default));
        Assert.False(await premium.IsPremiumAsync(123, 42, default));
        await Assert.ThrowsAsync<HttpRequestException>(() => premium.IsPremiumAsync(123, 42, default));
        _guilds.VerifyNoOtherCalls();
    }

    private sealed class PremiumHandler : HttpMessageHandler
    {
        private int _calls;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/internal/v1/identity/playback/123/premium", request.RequestUri!.PathAndQuery);
            var token = new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter);
            Assert.Equal("playback", token.Issuer);
            Assert.Equal("identity", Assert.Single(token.Audiences));
            Assert.Equal("42", token.Payload["actor_id"]);
            Assert.Equal("123", token.Payload["guild_id"]);
            ++_calls;
            return Task.FromResult(new HttpResponseMessage(_calls > 2 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new IdentityReply<bool>(_calls == 1))
            });
        }
    }

    [Fact]
    public async Task DiscordConfigSupportsMentionsAndReadOnlyShow()
    {
        var configure = new ConfigureMusicUseCase(_settings.Object, Update);
        _settings.Setup(s => s.GetAsync(123, default)).ReturnsAsync(new GuildMusicControlSettingsRecord(false, 55));
        Assert.False((await configure.ExecuteAsync(123, 42, "show", default)).Changed);
        _discord.VerifyNoOtherCalls();
        Assert.True((await configure.ExecuteAsync(123, 42, "dj-role <@&55>", default)).Changed);
        _settings.Verify(s => s.SetDjRoleAsync(123, 55, default), Times.Once);
        Assert.Equal("InvalidGuildSettings", (await configure.ExecuteAsync(123, 42, "vote-skip maybe", default)).Error);
    }
}
