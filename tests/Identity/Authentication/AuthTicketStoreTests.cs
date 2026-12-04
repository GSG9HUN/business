using MelodiasMario.Identity.Infrastructure.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class AuthTicketStoreTests
{
    [Fact]
    public async Task Consume_ConcurrentExchanges_OnlyOneReceivesUser()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var store = new AuthTicketStore(cache);
        var ticket = store.Create(42);

        var tasks = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() =>
            {
                var consumed = store.Consume(ticket, out var userId);

                return (Consumed: consumed, UserId: userId);
            }));

        var results = await Task.WhenAll(tasks);

        var winner = Assert.Single(results.Where(result => result.Consumed));

        Assert.Equal(42UL, winner.UserId);
        Assert.All(results.Where(result => !result.Consumed), result => Assert.Equal(0UL, result.UserId));
        Assert.False(store.Consume(ticket, out _));
    }
}
