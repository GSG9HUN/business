using System.Diagnostics;
using System.Net;
using Lavalink4NET;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Recovery;

public sealed class ProcessFenceTests
{
    private static readonly NodeSession Primary = new(new Uri("http://lavalink:2333"), "one");
    private static readonly NodeSession Backup = new(new Uri("http://lavalink-backup:2333"), "two");

    [Fact]
    public async Task MissingEvidenceAndUnknownOriginsNeverAuthorizeTransfer()
    {
        var fence = new LavalinkProcessFence(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        Assert.False(await fence.RevokeAsync(Primary, Backup, 1, default));
        Assert.False(await fence.RevokeAsync(Primary, Primary with
        {
            Id = "different"
        }, 1, default));
        Assert.False(await fence.RevokeAsync(Primary, new NodeSession(new Uri("http://elsewhere"), "three"), 1, default));
        Assert.False(await new LavalinkProcessFence(null).RevokeAsync(Primary, Backup, 1, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            fence.RevokeAsync(Primary, Backup, 1, new CancellationToken(true)));
    }

    [Theory]
    [InlineData(503, "[]", false)]
    [InlineData(200, "[{}]", false)]
    [InlineData(200, "{}", false)]
    [InlineData(200, "[]", true)]
    public async Task ReplacementRequiresAnEmptyAuthenticatedSession(int status, string body, bool ready)
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(x => x.CreateClient("PlaybackRecovery")).Returns(() => new HttpClient(new Handler(status, body)));
        var probe = new PlaybackRemoteProbe(factory.Object,
            Options.Create(new AudioServiceOptions { Passphrase = "local" }),
            new LavalinkRoutes(Primary.Origin, Backup.Origin));

        var error = await Record.ExceptionAsync(() => probe.RequireFreshSessionAsync(Backup, default));
        if (ready)
        {
            Assert.Null(error);
            probe.RememberHandoff(Primary, Backup);
            Assert.True(await probe.IsSessionGoneAsync("http://lavalink:2333", "one"));
        }
        else
        {
            Assert.True(error is HttpRequestException or InvalidDataException);
        }
    }

    private sealed class Handler(int status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.Host == "lavalink")
            {
                throw new HttpRequestException("Simulated unreachable primary");
            }

            Assert.Equal("http://lavalink-backup:2333/v4/sessions/two/players", request.RequestUri.AbsoluteUri);
            Assert.Equal("local", request.Headers.GetValues("Authorization").Single());
            return Task.FromResult(new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body) });
        }
    }

    [GuardFact]
    public async Task RealJvmsRejectStaleEpochAndSupportTwoSuccessiveTransfers()
    {
        var root = Directory.CreateTempSubdirectory("mm-fence-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = deadline.Token;
        var fence = new LavalinkProcessFence(root.FullName);
        var primary = Directory.CreateDirectory(fence.DirectoryFor(Primary.Origin)!).FullName;
        var backup = Directory.CreateDirectory(fence.DirectoryFor(Backup.Origin)!).FullName;
        var processes = new List<Process>();
        try
        {
            var a = await LaunchAsync(primary);
            var b = await LaunchAsync(backup);
            fence.Bind(Primary, 7);
            Assert.False(await fence.RevokeAsync(Primary, Backup, 6, ct));
            Assert.False(File.Exists(Path.Combine(primary, "revoke")));
            var factory = new Mock<IHttpClientFactory>();
            factory.Setup(x => x.CreateClient("PlaybackRecovery")).Returns(() => new HttpClient(new Handler(200, "[]")));
            var probe = new PlaybackRemoteProbe(factory.Object,
                Options.Create(new AudioServiceOptions { Passphrase = "local" }),
                new LavalinkRoutes(Primary.Origin, Backup.Origin));
            var owner = new NodeOwnership(probe, fence, NullLogger<NodeOwnership>.Instance);
            await Assert.ThrowsAsync<InvalidOperationException>(() => owner.RetireAsync(
                _ => Task.FromResult<(long, NodeSession?)>((8, Backup)), 7, Primary, Backup, ct));
            Assert.False(File.Exists(Path.Combine(primary, "revoke")));
            Assert.True(await owner.RetireAsync(
                _ => Task.FromResult<(long, NodeSession?)>((7, Primary)), 7, Primary, Backup, ct));
            await a.WaitForExitAsync(ct);
            Assert.Equal(75, a.ExitCode);
            Assert.False(b.HasExited);
            fence.Bind(Backup, 8);

            // The previous request must not stop a restarted JVM with the same hostname.
            var replacement = await LaunchAsync(primary);
            Assert.True(await fence.RevokeAsync(Backup, Primary, 8, ct));
            await b.WaitForExitAsync(ct);
            Assert.Equal(75, b.ExitCode);
            fence.Bind(Primary, 9);
            Assert.False(await fence.RevokeAsync(Primary, Backup, 7, ct));
            Assert.False(replacement.HasExited);

            // A process which already crashed needs no REST response.
            replacement.Kill();
            await replacement.WaitForExitAsync(ct);
            var restartedBackup = await LaunchAsync(backup);
            Assert.True(await fence.RevokeAsync(Primary, Backup, 9, ct));
            Assert.False(restartedBackup.HasExited);

            // A timeout must not be interpreted as permission to start a second player.
            var stuck = await LaunchAsync(primary, unresponsive: true);
            fence.Bind(Primary, 11);
            using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(650));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                fence.RevokeAsync(Primary, Backup, 11, timeout.Token));
            Assert.False(stuck.HasExited);
            Assert.False(restartedBackup.HasExited);
        }
        finally
        {
            foreach (var process in processes)
            {
                if (!process.HasExited)
                {
                    process.Kill();
                }

                await process.WaitForExitAsync();
                process.Dispose();
            }

            root.Delete(recursive: true);
        }

        async Task<Process> LaunchAsync(string slot, bool unresponsive = false)
        {
            var jar = Environment.GetEnvironmentVariable("MM_TEST_GUARD_JAR");
            var start = new ProcessStartInfo("java") { UseShellExecute = false, RedirectStandardOutput = true };
            if (!unresponsive)
            {
                start.ArgumentList.Add($"-javaagent:{jar}={slot}");
            }

            start.ArgumentList.Add("-cp");
            start.ArgumentList.Add(jar!);
            start.ArgumentList.Add("TestNode");
            if (unresponsive)
            {
                start.ArgumentList.Add(slot);
            }

            var process = Process.Start(start)!;
            processes.Add(process);
            Assert.Equal("ready", await process.StandardOutput.ReadLineAsync(ct));
            return process;
        }
    }

    private sealed class GuardFactAttribute : FactAttribute
    {
        public GuardFactAttribute()
        {
            if (!OperatingSystem.IsLinux() || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MM_TEST_GUARD_JAR")))
            {
                Skip = "Run deploy/local/test-lavalink-fence.sh on Linux with JDK 17+.";
            }
        }
    }
}
