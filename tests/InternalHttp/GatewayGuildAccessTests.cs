using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Identity.Core.Guilds;
using Microsoft.AspNetCore.TestHost;
using Moq;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GatewayGuildAccessTests
{
    private const string SkipPath = "/api/guilds/123/playback/skip";
    private const string SettingsPath = "/api/guilds/123/music-settings";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MissingOrInvalidSubjectNeverContactsAnOwner(bool invalidSubject)
    {
        await using var gateway = await StartAsync(UnexpectedRequest);
        using var http = invalidSubject ? Authorized(gateway, 0) : gateway.GetTestClient();

        using var skip = await http.PostAsync(SkipPath, null);
        using var read = await http.GetAsync(SettingsPath);
        using var update = await http.PostAsJsonAsync(SettingsPath, new
        {
            setting = "voteSkip",
            enabled = false
        });

        Assert.Equal(HttpStatusCode.Unauthorized, skip.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, update.StatusCode);
    }

    [Theory]
    [InlineData(SkipPath, false)]
    [InlineData(SkipPath, true)]
    [InlineData(SettingsPath, false)]
    [InlineData(SettingsPath, true)]
    public async Task MembershipPrecedesPremiumAndDenialNeverReachesPlayback(string path, bool member)
    {
        var access = new Mock<IGuildAccessRepository>(MockBehavior.Strict);
        var sequence = new MockSequence();
        access.InSequence(sequence).Setup(repository => repository.HasGuildAccessAsync(42, 123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);
        if (member)
        {
            access.InSequence(sequence).Setup(repository => repository.IsPremiumAsync(123, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
        }
        await using var identity = await IdentityOwnerFixture.StartAsync(access.Object);
        await using var gateway = await StartAsync(UnexpectedRequest, identity: identity);
        using var http = Authorized(gateway);

        using var response = path == SkipPath
            ? await http.PostAsync(path, null)
            : await http.PostAsJsonAsync(path, new
            {
                setting = "voteSkip",
                enabled = false
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        access.Verify(repository => repository.HasGuildAccessAsync(42, 123, It.IsAny<CancellationToken>()), Times.Once);
        access.Verify(repository => repository.IsPremiumAsync(123, It.IsAny<CancellationToken>()), member ? Times.Once() : Times.Never());
        access.VerifyNoOtherCalls();
        if (member)
        {
            Assert.True(response.Headers.CacheControl!.NoStore);
            var error = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("PremiumRequired", error.GetProperty("errorCode").GetString());
            Assert.Equal("not premium member", error.GetProperty("errorMessage").GetString());
        }
        else
        {
            Assert.Empty(await response.Content.ReadAsStringAsync());
        }
    }

    private static HttpResponseMessage UnexpectedRequest(HttpRequestMessage request) =>
        throw new InvalidOperationException($"Unexpected request to {request.RequestUri!.AbsolutePath}.");
}
