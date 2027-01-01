using System.Net;
using System.Net.Http.Json;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Host.Discord.Features.Guilds.Membership;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GuildMembershipWorkerTests
{
    [Fact]
    public async Task OutageIsIgnoredAndReadyOnlyReconcilesMissingGuildsOnItsShard()
    {
        const ulong kept = 2UL << 22, otherShard = 3UL << 22, absent = 4UL << 22;
        using var transport = new Recorder([kept, otherShard, absent]);
        var worker = Create(transport);
        worker.Deleted(kept, unavailable: true);
        worker.Ready(0, 2, [kept]);
        await RunUntilDeleteAsync(worker, transport);
        Assert.Equal([absent], transport.Deleted);
    }

    [Fact]
    public async Task RepeatedConfirmedRemovalIsCoalesced()
    {
        using var transport = new Recorder([]);
        var worker = Create(transport);
        worker.Deleted(10, unavailable: true);
        worker.Deleted(42, unavailable: false);
        worker.Deleted(42, unavailable: false);
        await RunUntilDeleteAsync(worker, transport);
        Assert.Equal([42UL], transport.Deleted);
    }

    private static GuildMembershipWorker Create(Recorder recorder)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalClients:identity:BaseAddress"] = "https://identity.invalid",
            ["InternalClients:identity:Key"] = Convert.ToBase64String(IdentityOwnerFixture.PlaybackKey)
        }).Build();
        var client = new IdentityMembershipClient(recorder, InternalClientSettings.Read(config, "playback", "identity"));
        return new GuildMembershipWorker(client, NullLogger<GuildMembershipWorker>.Instance);
    }

    private static async Task RunUntilDeleteAsync(GuildMembershipWorker worker, Recorder recorder)
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var task = worker.RunAsync(stop.Token);
        await recorder.DeletedOnce.Task.WaitAsync(stop.Token);
        await stop.CancelAsync();
        try
        {
            await task;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
    }

    private sealed class Recorder(ulong[] active) : HttpMessageHandler, IHttpClientFactory
    {
        internal readonly List<ulong> Deleted = [];
        internal readonly TaskCompletionSource DeletedOnce = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            if (request.Method == HttpMethod.Get)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(active) });
            }

            if (request.Method == HttpMethod.Post)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(1L) });
            }

            Assert.Equal(HttpMethod.Delete, request.Method);
            Deleted.Add(ulong.Parse(request.RequestUri!.Segments[^2].TrimEnd('/')));
            DeletedOnce.TrySetResult();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }
    }
}
