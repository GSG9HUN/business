using DC_bot.Configuration;
using DC_bot.Db;
using DC_bot.Repositories.Guilds;
using DC_bot.Repositories.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using Testcontainers.PostgreSql;

namespace DC_bot_tests.IntegrationTests.Persistence;

/// <summary>
/// Exercises the owner's creation use case through the existing PostgreSQL transaction boundary.
/// </summary>
[Trait("Category", "Integration")]
public sealed class PlaylistSnapshotTransactionTests
{
    [Fact]
    public async Task CreatePlaylist_ConcurrentDuplicateNames_OnlyOneCreates()
    {
        await using var postgresContainer = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .Build();

        await postgresContainer.StartAsync();

        var dbContextFactory = await CreateDatabaseAsync(postgresContainer.GetConnectionString());
        var guildDataRepository = new GuildDataRepository(dbContextFactory);

        await guildDataRepository.EnsureGuildExistsAsync(123);

        var playlistRepository = CreatePlaylistRepository(dbContextFactory, maxPlaylists: 5);
        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository);

        var firstCreation = createPlaylistUseCase.ExecuteAsync(123, " Mix ", CancellationToken.None);
        var secondCreation = createPlaylistUseCase.ExecuteAsync(123, "Mix", CancellationToken.None);
        var results = await Task.WhenAll(firstCreation, secondCreation);

        Assert.Single(results, result => result.Status == PlaylistCreationStatus.Created);
        Assert.Single(results, result => result.Status == PlaylistCreationStatus.AlreadyExists);

        var getPlaylistsUseCase = new GetPlaylistsUseCase(playlistRepository);
        var playlists = await getPlaylistsUseCase.ExecuteAsync(123, CancellationToken.None);
        var playlist = Assert.Single(playlists);

        Assert.Equal("Mix", playlist.Name);
        Assert.Equal(0, playlist.TrackCount);
    }

    [Fact]
    public async Task CreatePlaylist_ConcurrentFreeTierCreates_EnforcesCapAndGuildIsolation()
    {
        await using var postgresContainer = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .Build();

        await postgresContainer.StartAsync();

        var dbContextFactory = await CreateDatabaseAsync(postgresContainer.GetConnectionString());
        var guildDataRepository = new GuildDataRepository(dbContextFactory);

        await guildDataRepository.EnsureGuildExistsAsync(123);
        await guildDataRepository.EnsureGuildExistsAsync(456);

        var playlistRepository = CreatePlaylistRepository(dbContextFactory, maxPlaylists: 1);
        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository);

        var firstCreation = createPlaylistUseCase.ExecuteAsync(123, "A", CancellationToken.None);
        var secondCreation = createPlaylistUseCase.ExecuteAsync(123, "B", CancellationToken.None);
        var results = await Task.WhenAll(firstCreation, secondCreation);

        Assert.Single(results, result => result.Status == PlaylistCreationStatus.Created);
        Assert.Single(results, result => result.Status == PlaylistCreationStatus.LimitReached);

        var getPlaylistsUseCase = new GetPlaylistsUseCase(playlistRepository);
        var originalPlaylist = Assert.Single(await getPlaylistsUseCase.ExecuteAsync(123, CancellationToken.None));

        var otherGuildResult = await createPlaylistUseCase.ExecuteAsync(
            456, originalPlaylist.Name, CancellationToken.None);

        Assert.Equal(PlaylistCreationStatus.Created, otherGuildResult.Status);
        Assert.NotEqual(originalPlaylist.Id, otherGuildResult.PlaylistId);

        await guildDataRepository.UpsertPremiumAsync(123, true, null);

        var premiumResult = await createPlaylistUseCase.ExecuteAsync(123, "Premium", CancellationToken.None);

        Assert.Equal(PlaylistCreationStatus.Created, premiumResult.Status);
        Assert.Equal(2, (await getPlaylistsUseCase.ExecuteAsync(123, CancellationToken.None)).Count);

        await guildDataRepository.UpsertPremiumAsync(123, true, DateTimeOffset.UtcNow.AddMinutes(-1));

        var expiredPremiumResult = await createPlaylistUseCase.ExecuteAsync(
            123, "Expired", CancellationToken.None);

        Assert.Equal(PlaylistCreationStatus.LimitReached, expiredPremiumResult.Status);

        var otherGuildPlaylists = await getPlaylistsUseCase.ExecuteAsync(456, CancellationToken.None);

        Assert.Single(otherGuildPlaylists);
    }

    private static async Task<IDbContextFactory<BotDbContext>> CreateDatabaseAsync(string connectionString)
    {
        var dbContextOptions = new DbContextOptionsBuilder<BotDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        var dbContextFactory = new Mock<IDbContextFactory<BotDbContext>>();

        dbContextFactory.Setup(item => item.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new BotDbContext(dbContextOptions));

        await using var dbContext = new BotDbContext(dbContextOptions);

        await dbContext.Database.EnsureCreatedAsync();

        return dbContextFactory.Object;
    }

    private static LegacyPlaylistRepository CreatePlaylistRepository(
        IDbContextFactory<BotDbContext> dbContextFactory,
        int maxPlaylists)
    {
        var playlistOptions = Options.Create(new PlaylistOptions
        {
            MaxPlaylistsPerGuild = maxPlaylists
        });

        return new LegacyPlaylistRepository(
            new PlaylistRepository(dbContextFactory),
            new PlaylistTrackRepository(dbContextFactory),
            playlistOptions);
    }
}
