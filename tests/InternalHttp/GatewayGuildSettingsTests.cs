using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using Moq;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.GuildSettingsFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayGuildSettingsTests
{
    [Fact]
    public async Task ReadPreservesStringIdsAndNoStore()
    {
        await using var fixture = await StartAsync();

        using var response = await fixture.Http.GetAsync(SettingsPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("test", body.GetProperty("guildName").GetString());
        Assert.True(body.GetProperty("persistent").GetBoolean());
        Assert.True(body.GetProperty("voteSkip").GetBoolean());
        Assert.True(body.GetProperty("canManage").GetBoolean());
        Assert.False(body.GetProperty("autoplay").GetBoolean());
        Assert.Equal("18446744073709551615", body.GetProperty("djRoleId").GetString());
        var role = Assert.Single(body.GetProperty("roles").EnumerateArray());
        Assert.Equal("55", role.GetProperty("id").GetString());
        Assert.Equal("DJ", role.GetProperty("name").GetString());
        fixture.Commands.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("persistent", true, null)]
    [InlineData("persistent", false, null)]
    [InlineData("voteSkip", false, null)]
    [InlineData("autoplay", true, null)]
    [InlineData("djRole", null, "55")]
    [InlineData("djRole", null, null)]
    public async Task AcceptedChangeWritesOnceOnlyAtExecution(string key, bool? enabled, string? role)
    {
        await using var fixture = await StartAsync();
        var change = new GuildSettingsChange(key, enabled, role);
        fixture.ExpectCommand(change);

        using var response = await fixture.Http.PostAsJsonAsync(SettingsPath, change);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("/api/commands/id", response.Headers.Location!.OriginalString);
        Assert.Equal("""{"commandId":"id","type":"guild_settings","state":"pending"}""", await response.Content.ReadAsStringAsync());
        fixture.Commands.VerifyAll();
        fixture.Premium.VerifyNoOtherCalls();
        VerifyOnlySettingsReads(fixture);

        fixture.Premium.Setup(repository => repository.IsPremiumAsync(123, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var persistentUpdates = new List<bool>();
        var invalidated = new List<ulong>();
        if (key == "voteSkip")
        {
            fixture.Settings.Setup(repository => repository.SetVoteSkipAsync(123, false, default)).Returns(Task.CompletedTask).Verifiable(Times.Once);
        }
        if (key == "autoplay")
        {
            fixture.Settings.Setup(repository => repository.SetAutoplayAsync(123, true, default)).Returns(Task.CompletedTask).Verifiable(Times.Once);
        }
        if (key == "djRole")
        {
            ulong? expectedRole = role is null ? null : 55UL;
            fixture.Settings.Setup(repository => repository.SetDjRoleAsync(123, expectedRole, default)).Returns(Task.CompletedTask).Verifiable(Times.Once);
        }

        var error = await fixture.ExecutePendingAsync((value, _) =>
        {
            persistentUpdates.Add(value);
            return Task.FromResult<string?>(null);
        }, invalidated.Add);

        Assert.Null(error);
        Assert.Equal(key == "persistent" ? new[] { enabled!.Value } : [], persistentUpdates);
        Assert.Equal(key == "autoplay" ? new[] { 123UL } : [], invalidated);
        fixture.Discord.Verify(discord => discord.ReadAsync(123, 42, It.IsAny<CancellationToken>()), Times.Exactly(2));
        fixture.Premium.Verify(repository => repository.IsPremiumAsync(123, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Settings.Verify();
        fixture.Settings.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MobileRequestWithoutAKeyReceivesOneDurableSubmission()
    {
        await using var fixture = await StartAsync();
        fixture.Http.DefaultRequestHeaders.Remove("Idempotency-Key");
        fixture.ExpectCommand(new GuildSettingsChange("voteSkip", false), generatedKey: true);

        using var response = await fixture.Http.PostAsJsonAsync(SettingsPath, new
        {
            setting = "voteSkip",
            enabled = false
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Single(fixture.Commands.Invocations);
        fixture.Commands.VerifyAll();
        VerifyOnlySettingsReads(fixture);
    }

    [Theory]
    [InlineData("ManageGuildRequired")]
    [InlineData("UnknownGuildRole")]
    [InlineData("PremiumRequired")]
    [InlineData("GuildSettingsUnavailable")]
    public async Task RevocationAfterAcceptancePreventsTheWrite(string failure)
    {
        await using var fixture = await StartAsync();
        var change = new GuildSettingsChange("djRole", RoleId: "55");
        fixture.ExpectCommand(change);
        using var response = await fixture.Http.PostAsJsonAsync(SettingsPath, change);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        fixture.Discord.Setup(discord => discord.ReadAsync(123, 42, It.IsAny<CancellationToken>())).ReturnsAsync(Manager with
        {
            CanManage = failure != "ManageGuildRequired",
            Roles = failure == "UnknownGuildRole" ? [] : Manager.Roles
        });
        if (failure == "PremiumRequired")
        {
            fixture.Premium.Setup(repository => repository.IsPremiumAsync(123, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        }
        if (failure == "GuildSettingsUnavailable")
        {
            fixture.Premium.Setup(repository => repository.IsPremiumAsync(123, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException());
        }

        var error = await fixture.ExecutePendingAsync();

        Assert.Equal(failure, error);
        fixture.Discord.Verify(discord => discord.ReadAsync(123, 42, It.IsAny<CancellationToken>()), Times.Exactly(2));
        fixture.Premium.Verify(repository => repository.IsPremiumAsync(123, It.IsAny<CancellationToken>()),
            failure is "PremiumRequired" or "GuildSettingsUnavailable" ? Times.Once() : Times.Never());
        VerifyOnlySettingsReads(fixture);
    }

    [Theory]
    [InlineData("djRole", true, "55", "InvalidGuildSettings")]
    [InlineData("djRole", null, "0", "InvalidGuildSettings")]
    [InlineData("voteSkip", null, null, "InvalidGuildSettings")]
    [InlineData("djRole", null, "123", "UnknownGuildRole")]
    public async Task InvalidChangeNeverEnqueues(string key, bool? enabled, string? role, string expectedError)
    {
        await using var fixture = await StartAsync();

        using var response = await fixture.Http.PostAsJsonAsync(SettingsPath, new GuildSettingsChange(key, enabled, role));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedError, body.GetProperty("errorCode").GetString());
        fixture.Discord.Verify(discord => discord.ReadAsync(123, 42, It.IsAny<CancellationToken>()),
            expectedError == "UnknownGuildRole" ? Times.Once() : Times.Never());
        fixture.Commands.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MemberWithoutManagementPermissionCanReadButCannotUpdate()
    {
        await using var fixture = await StartAsync();
        fixture.Discord.Setup(discord => discord.ReadAsync(123, 42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Manager with
            {
                CanManage = false
            });

        var body = await fixture.Http.GetFromJsonAsync<JsonElement>(SettingsPath);
        using var response = await fixture.Http.PostAsJsonAsync(SettingsPath, new GuildSettingsChange("autoplay", true));

        Assert.False(body.GetProperty("canManage").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        fixture.Commands.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task LostDiscordMembershipForbidsReadsAndUpdates(HttpStatusCode status)
    {
        await using var fixture = await StartAsync();
        fixture.Discord.Setup(discord => discord.ReadAsync(123, 42, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Discord rejected access.", null, status));

        using var read = await fixture.Http.GetAsync(SettingsPath);
        using var update = await fixture.Http.PostAsJsonAsync(SettingsPath, new GuildSettingsChange("autoplay", true));

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        fixture.Commands.VerifyNoOtherCalls();
        fixture.Settings.VerifyNoOtherCalls();
    }

    private static void VerifyOnlySettingsReads(GuildSettingsFixture fixture)
    {
        fixture.Settings.Verify(repository => repository.GetAsync(123, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Settings.Verify(repository => repository.GetAutoplayAsync(123, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Settings.VerifyNoOtherCalls();
    }
}
