using DC_bot.Db;
using DC_bot.Repositories.Discovery;
using MelodiasMario.Discovery.Core.Favorites.Models;
using MelodiasMario.Discovery.Core.Favorites.UseCases;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;

namespace DC_bot_tests.UnitTests.Persistence;

[Trait("Category", "Unit")]
public sealed class FavoriteRepositoryTests
{
    [Fact]
    public async Task LegacyAdapterPreservesStablePagesAndOwnerIsolation()
    {
        var options = new DbContextOptionsBuilder<BotDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        var factory = new Mock<IDbContextFactory<BotDbContext>>();
        factory.Setup(item => item.CreateDbContextAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => new BotDbContext(options));
        var repository = new FavoriteRepository(factory.Object);
        var favoriteUseCase = new FavoriteUseCase(repository, new GetFavoritesUseCase(repository),
            new SaveFavoriteUseCase(repository), new RemoveFavoriteUseCase(repository));
        var seed = new FavoriteSource("youtube", "0", "original", "Title", "Author");
        for (var index = 0; index < 11; index++)
        {
            await favoriteUseCase.ExecuteAsync(42, new FavoriteRequest.Save(seed with { Identifier = index.ToString() }), default);
        }

        var duplicate = await favoriteUseCase.ExecuteAsync(42, new FavoriteRequest.Save(seed with { Encoded = "other" }), default);
        var first = Assert.Single(duplicate.Items);
        Assert.Equal("original", first.TrackIdentifier);
        var page = await favoriteUseCase.ExecuteAsync(42, new FavoriteRequest.List(1, false), default);
        Assert.Equal(11, page.Total);
        Assert.Equal(10, page.Items.Count);
        Assert.Equal(first.Id, page.Items.First().Id);
        var last = await favoriteUseCase.ExecuteAsync(42, new FavoriteRequest.List(3, true), default);
        Assert.Equal(2, last.Page);
        Assert.True(Assert.Single(last.Items).Id > page.Items.Last().Id);
        Assert.Empty((await favoriteUseCase.ExecuteAsync(42, new FavoriteRequest.List(3, false), default)).Items);
        Assert.Empty((await favoriteUseCase.ExecuteAsync(43, new FavoriteRequest.Current(seed), default)).Items);
        Assert.Empty((await favoriteUseCase.ExecuteAsync(43, new FavoriteRequest.Play(first.Id), default)).Items);
        Assert.False((await favoriteUseCase.ExecuteAsync(43, new FavoriteRequest.Remove(first.Id), default)).Removed);
        Assert.True((await favoriteUseCase.ExecuteAsync(42, new FavoriteRequest.Remove(first.Id), default)).Removed);
    }
}
