using DC_bot.Configuration;
using DC_bot.Db;
using DC_bot.Interface.Service.Persistence.Models.Playlists;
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

    [Fact]
    public async Task CreatePlaylist_SerializationFailureAtCommit_RetriesAndPersistsExactlyOnce()
    {
        await using var postgresContainer = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgresContainer.StartAsync();

        var dbContextFactory = await CreateDatabaseAsync(postgresContainer.GetConnectionString());
        var guildDataRepository = new GuildDataRepository(dbContextFactory);
        await guildDataRepository.EnsureGuildExistsAsync(123);
        await using var dbContext = await dbContextFactory.CreateDbContextAsync();

        // A deferred trigger runs at COMMIT. Sequence advances survive rollback,
        // making only the first commit fail independently of task scheduling.
        await dbContext.Database.ExecuteSqlRawAsync("""
            CREATE SEQUENCE playlist_commit_attempt;
            CREATE FUNCTION reject_first_commit() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF nextval('playlist_commit_attempt') = 1 THEN
                    RAISE EXCEPTION 'Synthetic serialization failure' USING ERRCODE = '40001';
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE CONSTRAINT TRIGGER reject_first_playlist_commit
                AFTER INSERT ON playlists DEFERRABLE INITIALLY DEFERRED
                FOR EACH ROW EXECUTE FUNCTION reject_first_commit();
            """);

        var playlistRepository = CreatePlaylistRepository(dbContextFactory, maxPlaylists: 1);
        var createPlaylistUseCase = new CreatePlaylistUseCase(playlistRepository);
        var getPlaylistsUseCase = new GetPlaylistsUseCase(playlistRepository);

        var result = await createPlaylistUseCase.ExecuteAsync(123, "Retry", CancellationToken.None);

        Assert.Equal(PlaylistCreationStatus.Created, result.Status);
        var playlist = Assert.Single(await getPlaylistsUseCase.ExecuteAsync(123, CancellationToken.None));
        Assert.Equal(result.PlaylistId, playlist.Id);
        Assert.Equal("Retry", playlist.Name);
    }

    [Fact]
    public async Task CatalogChanges_RespectGuildNameAndTrackOwnership()
    {
        await using var postgresContainer = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgresContainer.StartAsync();

        var dbContextFactory = await CreateDatabaseAsync(postgresContainer.GetConnectionString());
        var playlistRepository = new PlaylistRepository(dbContextFactory);
        var ownerPlaylistRepository = CreatePlaylistRepository(dbContextFactory, maxPlaylists: 5);
        var renamePlaylistUseCase = new RenamePlaylistUseCase(ownerPlaylistRepository);
        var deletePlaylistUseCase = new DeletePlaylistUseCase(ownerPlaylistRepository);
        var setPlaylistArtworkUseCase = new SetPlaylistArtworkUseCase(ownerPlaylistRepository);
        var track = new PlaylistTrackCreateRecord("test", "track", "https://example.invalid/track");
        var firstId = await playlistRepository.CreateSnapshotAsync(123, "Mix", [track], 5, 5, CancellationToken.None);
        var otherId = await playlistRepository.CreateSnapshotAsync(456, "Mix", [track], 5, 5, CancellationToken.None);
        Assert.NotNull(firstId);
        Assert.NotNull(otherId);
        var original = new PlaylistMutationTarget(123, firstId.Value, "Mix");
        var wrongGuild = new PlaylistMutationTarget(456, firstId.Value);

        Assert.Equal(PlaylistMutationStatus.TargetChanged,
            await deletePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.Resolved(wrongGuild), CancellationToken.None));
        Assert.Equal(PlaylistMutationStatus.TargetChanged,
            await setPlaylistArtworkUseCase.ExecuteAsync(wrongGuild, null, CancellationToken.None));
        Assert.Equal(PlaylistMutationStatus.Updated,
            await renamePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(123, " Mix "), " New ", CancellationToken.None));
        await playlistRepository.CreatePlaylistAsync(123, "Mix");

        Assert.Equal(PlaylistMutationStatus.AlreadyExists,
            await renamePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(123, "New"), "Mix", CancellationToken.None));
        Assert.Equal(PlaylistMutationStatus.AlreadyExists,
            await ownerPlaylistRepository.RenameAsync(new PlaylistMutationTarget(123, firstId.Value), "Mix", CancellationToken.None));
        Assert.Equal(PlaylistMutationStatus.TargetChanged,
            await deletePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.Resolved(original), CancellationToken.None));
        Assert.Equal(PlaylistMutationStatus.Updated,
            await deletePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(123, "New"), CancellationToken.None));

        Assert.True(await playlistRepository.ExistsAsync(123, "Mix", CancellationToken.None));
        Assert.Empty(await ownerPlaylistRepository.GetTracksAsync(firstId.Value, CancellationToken.None));
        Assert.Single(await ownerPlaylistRepository.GetTracksAsync(otherId.Value, CancellationToken.None));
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
