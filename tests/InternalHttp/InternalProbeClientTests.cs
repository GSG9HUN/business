using System.Net;
using Microsoft.Extensions.Configuration;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients;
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
    public async Task TypedClientMapsStatusWithoutRetry(HttpStatusCode status, InternalCallStatus expected)
    {
        var calls = 0;
        using var http = new HttpClient(new StubHandler((request, _) =>
        {
            calls++;
            Assert.Equal("https://playback.local/internal/v1/probe/guilds/123", request.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.True(request.Headers.Contains("X-Correlation-Id"));
            return Task.FromResult(new HttpResponseMessage(status));
        }));
        var client = new PlaybackServiceClient(http, Settings());
        Assert.Equal(expected, await client.ProbeGuildAsync(new InternalActor(42, 123)));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task TransportTimeoutIsDistinctFromCallerCancellation()
    {
        using var http = new HttpClient(new StubHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException("timeout"))));
        var client = new PlaybackServiceClient(http, Settings());
        Assert.Equal(InternalCallStatus.Timeout, await client.ProbeAsync());
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.ProbeAsync(cts.Token));
    }

    [Fact]
    public async Task TransportFailureIsUnavailable()
    {
        using var http = new HttpClient(new StubHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("unavailable"))));
        Assert.Equal(InternalCallStatus.Unavailable, await new PlaybackServiceClient(http, Settings()).ProbeAsync());
    }

    [Theory]
    [InlineData("http://playback.local")]
    [InlineData("https://user:password@playback.local")]
    [InlineData("https://playback.local/path")]
    [InlineData("https://playback.local/?query=1")]
    public void UnsafeOriginsAreRejected(string url)
        => Assert.Throws<InvalidOperationException>(() => Settings(url));

    [Fact]
    public void ReusedCredentialsAcrossTargetsAreRejected()
    {
        var key = Convert.ToBase64String(new byte[32]);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalClients:playback:Key"] = key,
            ["InternalClients:identity:Key"] = key
        }).Build();
        Assert.Throws<InvalidOperationException>(() =>
            InternalClientRegistration.EnsureDistinctKeys(config, "playback", "identity"));
    }

    private static InternalClientSettings Settings(string origin = "https://playback.local")
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalClients:playback:BaseAddress"] = origin,
            ["InternalClients:playback:Key"] = Convert.ToBase64String(new byte[32])
        }).Build();
        return InternalClientSettings.Read(config, "mobile-gateway", "playback");
    }

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => send(request, cancellationToken);
    }
}
