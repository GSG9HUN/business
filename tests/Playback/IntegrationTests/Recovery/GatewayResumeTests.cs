using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using DSharpPlus;
using DSharpPlus.Extensions;
using DSharpPlus.Net.Gateway;
using MelodiasMario.Playback.Host.Hosting.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Recovery;

public sealed class GatewayResumeTests
{
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":45000}}""";
    private const string Ready = """{"op":0,"t":"READY","s":42,"d":{"v":10,"user":{"id":"7","username":"local","discriminator":"0"},"guilds":[],"session_id":"local-session","resume_gateway_url":"wss://resume.invalid","application":{"id":"7","flags":0}}}""";

    [Fact]
    public void ProductionRegistrationCreatesIndependentTransports()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDiscordRuntime("test-token");
        using var provider = services.BuildServiceProvider();
        var first = provider.GetRequiredService<ITransportService>();
        Assert.IsType<MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery.GatewayResumeTransport>(first);
        Assert.NotSame(first, provider.GetRequiredService<ITransportService>());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task OpcodeSevenUsesNativeResumeWithLatestSequence(bool stream, bool invalid)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        var transport = new ScriptedTransport();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDiscordClient("test-token", DiscordIntents.Guilds);
        services.AddTransient<ITransportService>(_ => transport);
        DiscordServiceCollectionExtensions.AddGatewayResume(services);
        using var provider = services.BuildServiceProvider();
        var gateway = provider.GetRequiredService<IGatewayClient>();
        transport.Push(Hello);
        await gateway.ConnectAsync("wss://first.invalid/?v=10&encoding=json", null, null, null, null)
            .AsTask().WaitAsync(limit.Token);
        Assert.Equal(2, (await transport.NextAsync(limit.Token)).GetProperty("op").GetInt32());
        transport.Push(Ready);
        transport.Push("""{"op":0,"t":"GUILD_DELETE","s":43,"d":{"id":"11","unavailable":true}}""");
        transport.Push("""{"d":null,"op":7}""", stream);
        transport.Push(Hello);
        var resume = await transport.NextAsync(limit.Token);
        Assert.Equal(6, resume.GetProperty("op").GetInt32());
        Assert.Equal(43, resume.GetProperty("d").GetProperty("seq").GetInt32());
        Assert.Equal("local-session", resume.GetProperty("d").GetProperty("session_id").GetString());
        Assert.Equal("wss://resume.invalid/?v=10&encoding=json", transport.LastUrl);
        Assert.Equal(4000, (int)transport.LastClose);
        if (invalid)
        {
            transport.Push("""{"op":9,"d":false}""");
            transport.Push(Hello);
            Assert.Equal(2, (await transport.NextAsync(limit.Token)).GetProperty("op").GetInt32());
            transport.Push(Ready);
        }
        else
        {
            transport.Push("""{"op":0,"t":"RESUMED","s":44,"d":{"_trace":[]}}""");
        }

        while (!gateway.IsConnected)
        {
            await Task.Delay(10, limit.Token);
        }

        transport.ShuttingDown = true;
        await gateway.DisconnectAsync().AsTask().WaitAsync(limit.Token);
        Assert.Equal(WebSocketCloseStatus.NormalClosure, transport.LastClose);
    }

    private sealed class ScriptedTransport : ITransportService
    {
        private readonly Channel<TransportFrame> _incoming = Channel.CreateUnbounded<TransportFrame>();
        private readonly Channel<JsonElement> _outgoing = Channel.CreateUnbounded<JsonElement>();
        public WebSocketCloseStatus LastClose
        {
            get; private set;
        }
        internal bool ShuttingDown
        {
            get; set;
        }
        public string? LastUrl
        {
            get; private set;
        }

        internal void Push(string json, bool stream = false) =>
            _incoming.Writer.TryWrite(new TransportFrame(stream ? new MemoryStream(Encoding.UTF8.GetBytes(json)) : json));

        internal ValueTask<JsonElement> NextAsync(CancellationToken ct) => _outgoing.Reader.ReadAsync(ct);
        public ValueTask<TransportFrame> ReadAsync() => _incoming.Reader.ReadAsync();

        public ValueTask ConnectAsync(string url, int? shardId)
        {
            LastUrl = url;
            return ValueTask.CompletedTask;
        }

        public ValueTask WriteAsync(byte[] payload)
        {
            var json = JsonSerializer.Deserialize<JsonElement>(payload);
            if (json.GetProperty("op").GetInt32() != 1)
            {
                _outgoing.Writer.TryWrite(json);
            }

            return ValueTask.CompletedTask;
        }

        public ValueTask DisconnectAsync(WebSocketCloseStatus closeStatus)
        {
            LastClose = closeStatus;
            if (ShuttingDown && closeStatus == WebSocketCloseStatus.NormalClosure)
            {
                _incoming.Writer.TryWrite(new TransportFrame(1000));
            }

            return ValueTask.CompletedTask;
        }

        public void Dispose() => _incoming.Writer.TryComplete();
    }
}
