using MelodiasMario.Identity.Infrastructure.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class OAuthStateStoreTests
{
    [Fact]
    public async Task Consume_ConcurrentCallbacks_OnlyOneSucceeds()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var store = new OAuthStateStore(cache);
        var state = store.Create();

        var tasks = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() => store.Consume(state)));

        var results = await Task.WhenAll(tasks);

        Assert.Single(results.Where(result => result));
        Assert.False(store.Consume(state));
    }
}
