using System.Net;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class InternalProbeClientTests
{
    [Theory]
    [InlineData(HttpStatusCode.NoContent, InternalCallStatus.Success)]
    [InlineData(HttpStatusCode.Unauthorized, InternalCallStatus.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, InternalCallStatus.Forbidden)]
    [InlineData(HttpStatusCode.NotFound, InternalCallStatus.NotFound)]
    [InlineData(HttpStatusCode.Conflict, InternalCallStatus.Conflict)]
    [InlineData(HttpStatusCode.ServiceUnavailable, InternalCallStatus.Unavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout, InternalCallStatus.Timeout)]
    [InlineData(HttpStatusCode.Found, InternalCallStatus.UnexpectedResponse)]
    [InlineData(HttpStatusCode.OK, InternalCallStatus.UnexpectedResponse)]
    public async Task ProbeGuildAsync_MapsStatusWithoutRetry(HttpStatusCode status, InternalCallStatus expected)
    {
        var calls = 0;

        using var httpClient = new HttpClient(new StubHttpMessageHandler((request, _) =>
        {
            calls++;

            Assert.Equal("https://playback.local/internal/v1/probe/guilds/123", request.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.True(request.Headers.Contains("X-Correlation-Id"));

            return Task.FromResult(new HttpResponseMessage(status));
        }));

        var playbackServiceClient = new PlaybackServiceClient(httpClient, CreateInternalClientSettings());

        var actual = await playbackServiceClient.ProbeGuildAsync(new InternalActor(42, 123));

        Assert.Equal(expected, actual);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task ProbeAsync_TransportTimeout_ReturnsTimeout()
    {
        using var httpClient = new HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException("timeout"))));

        var playbackServiceClient = new PlaybackServiceClient(httpClient, CreateInternalClientSettings());

        var result = await playbackServiceClient.ProbeAsync();

        Assert.Equal(InternalCallStatus.Timeout, result);
    }

    [Fact]
    public async Task ProbeAsync_CallerCancellation_PropagatesCancellation()
    {
        using var httpClient = new HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException("timeout"))));

        var playbackServiceClient = new PlaybackServiceClient(httpClient, CreateInternalClientSettings());

        using var cancellationSource = new CancellationTokenSource();

        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => playbackServiceClient.ProbeAsync(cancellationSource.Token));
    }

    [Fact]
    public async Task ProbeAsync_TransportFailure_ReturnsUnavailable()
    {
        using var httpClient = new HttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("unavailable"))));

        var playbackServiceClient = new PlaybackServiceClient(httpClient, CreateInternalClientSettings());

        var result = await playbackServiceClient.ProbeAsync();

        Assert.Equal(InternalCallStatus.Unavailable, result);
    }

    [Theory]
    [InlineData("http://playback.local")]
    [InlineData("https://user:password@playback.local")]
    [InlineData("https://playback.local/path")]
    [InlineData("https://playback.local/?query=1")]
    public void ReadSettings_RejectsUnsafeOrigins(string url)
    {
        Assert.Throws<InvalidOperationException>(() => CreateInternalClientSettings(url));
    }

    [Fact]
    public void EnsureDistinctKeys_RejectsReusedCredentialsAcrossTargets()
    {
        var key = Convert.ToBase64String(new byte[32]);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["InternalClients:playback:Key"] = key,
                ["InternalClients:identity:Key"] = key
            })
            .Build();

        Assert.Throws<InvalidOperationException>(() =>
            InternalClientRegistration.EnsureDistinctKeys(configuration, "playback", "identity"));
    }

    private static InternalClientSettings CreateInternalClientSettings(string origin = "https://playback.local")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["InternalClients:playback:BaseAddress"] = origin,
                ["InternalClients:playback:Key"] = Convert.ToBase64String(new byte[32])
            })
            .Build();

        return InternalClientSettings.Read(configuration, "mobile-gateway", "playback");
    }
}
