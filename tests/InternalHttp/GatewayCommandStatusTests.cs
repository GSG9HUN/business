using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayCommandStatusTests
{
    private const string StatusPath = "/api/commands/id";
    private static readonly BotControlCommandRecord Pending = new("id", 123, 42, "pause",
        BotControlCommandState.Pending, null, null, DateTimeOffset.UnixEpoch, null, null, null);

    [Theory]
    [InlineData(BotControlCommandState.Done, "done", null, false)]
    [InlineData(BotControlCommandState.Failed, "failed", "Player disconnected", true)]
    public async Task AcceptedLocationTracksTheSameCommandAndRechecksAccessOnEveryPoll(
        BotControlCommandState state, string expectedState, string? error, bool stillMember)
    {
        var access = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        access.SetupSequence(x => x.HasGuildAccessAsync(42, 123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true).ReturnsAsync(true).ReturnsAsync(stillMember);
        access.SetupSequence(x => x.IsPremiumAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true).ReturnsAsync(true).ReturnsAsync(false);
        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);
        commands.Setup(x => x.EnqueueOnceAsync(123, 42, "pause", null, "retry", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Pending);
        var completed = Pending with
        {
            State = state,
            PayloadJson = "private",
            ErrorMessage = error,
            ResultJson = "{}",
            ClaimedAtUtc = Pending.CreatedAtUtc.AddSeconds(1),
            CompletedAtUtc = Pending.CreatedAtUtc.AddSeconds(2)
        };
        commands.Setup(x => x.GetByCommandIdAsync("id", It.IsAny<CancellationToken>())).ReturnsAsync(completed);

        await using var identity = await IdentityOwnerFixture.StartAsync(access.Object);
        await using var playback = await PlaybackCommandFixture.StartAsync(b => b.Services.AddSingleton(commands.Object));
        await using var gateway = await StartAsync(UnexpectedRequest, playback, identity: identity);
        using var http = Authorized(gateway);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/guilds/123/playback/pause");
        request.Headers.Add("Idempotency-Key", "retry");

        using var accepted = await http.SendAsync(request);
        Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        var location = accepted.Headers.Location;
        Assert.Equal(StatusPath, location?.OriginalString);
        var receipt = await accepted.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("id", receipt.GetProperty("commandId").GetString());
        Assert.Equal("pause", receipt.GetProperty("type").GetString());
        Assert.Equal("pending", receipt.GetProperty("state").GetString());

        using var status = await http.GetAsync(location);
        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        var body = await status.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("id", body.GetProperty("commandId").GetString());
        Assert.Equal("123", body.GetProperty("guildId").GetString());
        Assert.Equal("pause", body.GetProperty("type").GetString());
        Assert.Equal(expectedState, body.GetProperty("state").GetString());
        Assert.Equal(error, body.GetProperty("errorMessage").GetString());
        Assert.Equal("{}", body.GetProperty("resultJson").GetString());
        Assert.Equal(completed.CreatedAtUtc, body.GetProperty("createdAtUtc").GetDateTimeOffset());
        Assert.Equal(completed.ClaimedAtUtc, body.GetProperty("claimedAtUtc").GetDateTimeOffset());
        Assert.Equal(completed.CompletedAtUtc, body.GetProperty("completedAtUtc").GetDateTimeOffset());
        Assert.False(body.TryGetProperty("payloadJson", out _));
        Assert.False(body.TryGetProperty("userId", out _));

        using var denied = await http.GetAsync(location);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.DoesNotContain("resultJson", await denied.Content.ReadAsStringAsync());
        access.Verify(x => x.HasGuildAccessAsync(42, 123, It.IsAny<CancellationToken>()), Times.Exactly(3));
        access.Verify(x => x.IsPremiumAsync(123, It.IsAny<CancellationToken>()), Times.Exactly(stillMember ? 3 : 2));
    }

    [Fact]
    public async Task AnonymousMissingAndForeignCommandsNeverReachGuildLookup()
    {
        var commands = new Mock<IBotControlCommandsRepository>(MockBehavior.Strict);
        commands.Setup(x => x.GetByCommandIdAsync("id", It.IsAny<CancellationToken>())).ReturnsAsync(Pending);
        commands.Setup(x => x.GetByCommandIdAsync("unknown", It.IsAny<CancellationToken>())).ReturnsAsync((BotControlCommandRecord?)null);
        await using var playback = await PlaybackCommandFixture.StartAsync(b => b.Services.AddSingleton(commands.Object));
        await using var gateway = await StartAsync(UnexpectedRequest, playback);
        using var anonymous = gateway.GetTestClient();
        using var other = Authorized(gateway, 43);

        using var unauthorized = await anonymous.GetAsync(StatusPath);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Empty(commands.Invocations);
        using var missing = await other.GetAsync("/api/commands/unknown");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var forbidden = await other.GetAsync(StatusPath);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Empty(await forbidden.Content.ReadAsStringAsync());
        Assert.True(forbidden.Headers.CacheControl!.NoStore);
        commands.Verify(x => x.GetByCommandIdAsync("id", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("another", 42)]
    [InlineData("id", 43)]
    public async Task InconsistentOwnerResponseCannotExposeAResult(string commandId, ulong userId)
    {
        var command = new BotCommandContract(commandId, 123, userId, "pause", "Done", null,
            DateTimeOffset.UnixEpoch, null, null, "private");
        await using var gateway = await StartAsync(request =>
            request.RequestUri!.AbsolutePath == "/internal/v1/playback/commands/id" ? Reply(command) : UnexpectedRequest(request));
        using var http = Authorized(gateway);

        using var response = await http.GetAsync(StatusPath);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("private", await response.Content.ReadAsStringAsync());
    }

    private static HttpResponseMessage UnexpectedRequest(HttpRequestMessage request) =>
        throw new InvalidOperationException($"Unexpected request to {request.RequestUri!.AbsolutePath}.");
}
