using DC_bot.Db;
using DC_bot.Entities.Playlists;
using DC_bot.Repositories.Guilds;
using Microsoft.EntityFrameworkCore;
using Moq;
using Testcontainers.PostgreSql;

namespace DC_bot_tests.IntegrationTests.Persistence;

/// <summary>
/// Protects the existing PostgreSQL guild-to-playlist relationship until database separation.
/// </summary>
[Trait("Category", "Integration")]
public sealed class GuildOwnershipIntegrationTests
{
    [Fact]
    public async Task GuildDeletion_CascadesToPlaylistsAndTracksInLegacySchema()
    {
        const ulong guildId = 123;

        await using var postgres = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .Build();

        await postgres.StartAsync();

        var dbContextOptions = new DbContextOptionsBuilder<BotDbContext>()
            .UseNpgsql(postgres.GetConnectionString())
            .Options;

        var dbContextFactory = new Mock<IDbContextFactory<BotDbContext>>();

        dbContextFactory.Setup(item => item.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new BotDbContext(dbContextOptions));

        await using var dbContext = new BotDbContext(dbContextOptions);

        await dbContext.Database.EnsureCreatedAsync();

        var guildDataRepository = new GuildDataRepository(dbContextFactory.Object);

        await guildDataRepository.EnsureGuildExistsAsync(guildId);

        var playlist = new PlaylistEntity
        {
            GuildId = guildId,
            Name = "Ownership fixture"
        };

        playlist.Tracks.Add(new PlaylistTrackEntity
        {
            OrderNumber = 1,
            Source = "youtube",
            TrackIdentifier = "fixture",
            TrackUri = "https://example.invalid/fixture"
        });

        dbContext.Playlists.Add(playlist);

        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        Assert.Equal(1, await dbContext.Playlists.CountAsync());
        Assert.Equal(1, await dbContext.PlaylistTracks.CountAsync());

        // Execute a database-side deletion, rather than relying on EF client-side cascade tracking.
        await dbContext.GuildData.Where(guild => guild.GuildId == guildId).ExecuteDeleteAsync();

        Assert.False(await dbContext.Playlists.AnyAsync());
        Assert.False(await dbContext.PlaylistTracks.AnyAsync());
        Assert.False(await guildDataRepository.IsPremiumAsync(guildId));
    }
}
