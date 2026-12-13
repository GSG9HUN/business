using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Host.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class PlaybackCommandEndpointTests
{
    [Fact]
    public async Task GatewayUsesDistinctScopesForSubmitStatusAndFeed()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = "true",
            ["InternalAuth:Callers:mobile-gateway"] = key,
            ["InternalClients:playback:BaseAddress"] = "https://playback.invalid",
            ["InternalClients:playback:Key"] = key
        });
        Assert.True(InternalRequestAuthentication.Register(builder.Services, builder.Configuration));
        builder.Services.AddSingleton<IPlaybackCommandBridge, FakeBridge>();
        await using var app = builder.Build();
        PlaybackCommandEndpoints.Map(app);
        await app.StartAsync();

        using var http = app.GetTestClient();
        var settings = InternalClientSettings.Read(builder.Configuration, "mobile-gateway", "playback");
        var client = new PlaybackCommandClient(http, settings);
        var request = new SubmitBotCommand(123, 42, "guild_settings", "{}", "key");
        var command = await client.SubmitAsync(request, default);
        Assert.Equal("cmd", command.CommandId);
        Assert.Equal(command, await client.StatusAsync(command.CommandId, 42, default));
        Assert.Null(await client.StatusAsync(command.CommandId, 43, default));
        Assert.Equal(5, (await client.PollAsync(123, 4, default)).Head);

        const string events = "/internal/v1/playback/events?guildId=123";
        using var unsigned = await http.GetAsync(events);
        Assert.Equal(HttpStatusCode.Unauthorized, unsigned.StatusCode);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(new InternalActor(43, 123)));
        using var delegated = await http.GetAsync(events);
        Assert.Equal(HttpStatusCode.Forbidden, delegated.StatusCode);
        using var spoofed = await http.PostAsJsonAsync("/internal/v1/playback/commands", request);
        Assert.Equal(HttpStatusCode.Forbidden, spoofed.StatusCode);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(new InternalActor(42, 123)));
        using var unkeyed = await http.PostAsJsonAsync("/internal/v1/playback/commands", request with
        {
            Key = null
        });
        Assert.Equal(HttpStatusCode.BadRequest, unkeyed.StatusCode);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken());
        using var service = await http.GetAsync(events);
        Assert.True(service.Headers.CacheControl!.NoStore);
        using var unscoped = await http.GetAsync("/internal/v1/playback/commands/cmd");
        Assert.Equal(HttpStatusCode.Forbidden, unscoped.StatusCode);
    }

    private sealed class FakeBridge : IPlaybackCommandBridge
    {
        private readonly BotCommandContract _command = new("cmd", 123, 42, "guild_settings", "Pending", null,
            DateTimeOffset.UtcNow, null, null, null);

        public Task<BotCommandContract> SubmitAsync(SubmitBotCommand request, CancellationToken cancellationToken)
        {
            Assert.Equal("key", request.Key);
            return Task.FromResult(_command);
        }

        public Task<BotCommandContract?> StatusAsync(string commandId, ulong userId, CancellationToken cancellationToken) =>
            Task.FromResult(commandId == _command.CommandId && userId == _command.UserId ? _command : null);

        public Task<PlaybackEventPage> PollAsync(ulong guildId, long? after, CancellationToken cancellationToken) =>
            Task.FromResult(new PlaybackEventPage(guildId, (after ?? 0) + 1, []));
    }
}
