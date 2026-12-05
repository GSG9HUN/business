using MelodiasMario.Identity.Infrastructure.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class AuthTicketStoreTests
{
    [Fact]
    public async Task Consume_ConcurrentExchanges_OnlyOneReceivesUser()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var authTicketStore = new AuthTicketStore(memoryCache);
        var ticket = authTicketStore.Create(42);

        var tasks = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() =>
            {
                var consumed = authTicketStore.Consume(ticket, out var userId);

                return (Consumed: consumed, UserId: userId);
            }));

        var results = await Task.WhenAll(tasks);

        var winner = Assert.Single(results, result => result.Consumed);

        Assert.Equal(42UL, winner.UserId);
        Assert.All(results.Where(result => !result.Consumed), result => Assert.Equal(0UL, result.UserId));
        Assert.False(authTicketStore.Consume(ticket, out _));
    }
}
