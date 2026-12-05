using MelodiasMario.Identity.Infrastructure.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class OAuthStateStoreTests
{
    [Fact]
    public async Task Consume_ConcurrentCallbacks_OnlyOneSucceeds()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var oauthStateStore = new OAuthStateStore(memoryCache);
        var state = oauthStateStore.Create();

        var tasks = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() => oauthStateStore.Consume(state)));

        var results = await Task.WhenAll(tasks);

        Assert.Single(results, result => result);
        Assert.False(oauthStateStore.Consume(state));
    }
}
