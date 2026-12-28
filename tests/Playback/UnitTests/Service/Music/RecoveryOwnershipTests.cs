using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

public sealed class RecoveryOwnershipTests
{
    [Fact]
    public async Task EveryHandoffNeedsPositiveEvidenceEvenIfSessionIdentifiersCollide()
    {
        var a = new NodeSession(new Uri("http://a"), "same");
        var b = new NodeSession(new Uri("http://b"), "same");
        Assert.False(await NodeOwnership.CanPublishAsync(a, b, false, a, _ => Task.FromResult(false)));
        Assert.False(await NodeOwnership.CanPublishAsync(a, a, true, null, _ => Task.FromResult(true)));
        Assert.True(await NodeOwnership.CanPublishAsync(a, a, true, a, _ => throw new Exception()));
        Assert.True(await NodeOwnership.CanPublishAsync(a, b, false, a, old => Task.FromResult(old == a)));
        Assert.False(await NodeOwnership.CanPublishAsync(b, a, false, b, old => Task.FromResult(old == a)));
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            NodeOwnership.CanPublishAsync(b, a, false, b, _ => throw new HttpRequestException()));
    }
}
