using DC_bot.BotControl;
using DC_bot.Configuration;
using DC_bot.Db;
using DC_bot.Interface.Service.Persistence.Models.Playlists;
using DC_bot.Repositories.BotControl;
using DC_bot.Repositories.Guilds;
using DC_bot.Repositories.Playlists;
using MelodiasMario.Playback.Persistence.Messaging;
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
        await using var postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
            .Build();

        await postgresContainer.StartAsync();

        var dbContextFactory = await CreateDatabaseAsync(postgresContainer.GetConnectionString());
        var guildIdentityRepository = new GuildIdentityRepository(dbContextFactory);

        await guildIdentityRepository.EnsureGuildExistsAsync(123);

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
        await using var postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
            .Build();

        await postgresContainer.StartAsync();

        var dbContextFactory = await CreateDatabaseAsync(postgresContainer.GetConnectionString());
        var guildIdentityRepository = new GuildIdentityRepository(dbContextFactory);

        await guildIdentityRepository.EnsureGuildExistsAsync(123);
        await guildIdentityRepository.EnsureGuildExistsAsync(456);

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

        await guildIdentityRepository.UpsertPremiumAsync(123, true, null);

        var premiumResult = await createPlaylistUseCase.ExecuteAsync(123, "Premium", CancellationToken.None);

        Assert.Equal(PlaylistCreationStatus.Created, premiumResult.Status);
        Assert.Equal(2, (await getPlaylistsUseCase.ExecuteAsync(123, CancellationToken.None)).Count);

        await guildIdentityRepository.UpsertPremiumAsync(123, true, DateTimeOffset.UtcNow.AddMinutes(-1));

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
        var guildIdentityRepository = new GuildIdentityRepository(dbContextFactory);
        await guildIdentityRepository.EnsureGuildExistsAsync(123);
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

    [Fact]
    public async Task TrackWrites_ReplayLimitsAndParallelReorderPreserveTheSnapshot()
    {
        await using var postgresContainer = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgresContainer.StartAsync();
        var factory = await CreateDatabaseAsync(postgresContainer.GetConnectionString());
        var commands = new BotControlCommandsRepository<BotDbContext>(factory);
        var writer = new PlaylistTrackWriter(factory, Options.Create(new PlaylistOptions
        {
            MaxTracksPerPlaylist = 3,
            MaxImportedTracks = 2
        }));
        var playlists = CreatePlaylistRepository(factory, 5);
        var ct = CancellationToken.None;
        var track = new PlaylistTrackInput("test", "same", "https://example.org/song");
        var import = await commands.EnqueueAsync(123, 42, BotControlCommandTypes.ImportPlaylist, ct);
        var add = await commands.EnqueueAsync(123, 42, BotControlCommandTypes.AddSong, ct);

        var tooMany = await writer.ImportAsync(123, "Large", [track, track, track], null, ct);
        Assert.Equal(TrackChangeStatus.TrackLimitExceeded, tooMany.Status);
        Assert.False(await playlists.ExistsAsync(123, "Large", ct));

        // Force the second insert to fail after the playlist and receipt were staged.
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE playlist_tracks ADD CONSTRAINT reject_fixture CHECK (track_identifier <> 'reject')", ct);
        await Assert.ThrowsAsync<DbUpdateException>(() => writer.ImportAsync(
            123, "Mix", [track, track with { TrackIdentifier = "reject" }], import.CommandId, ct));
        Assert.False(await playlists.ExistsAsync(123, "Mix", ct));
        Assert.Null((await commands.GetByCommandIdAsync(import.CommandId, ct))!.PlaylistSavedCount);

        var saved = await writer.ImportAsync(123, "Mix", [track, track], import.CommandId, ct);
        Assert.Equal(new TrackChange(TrackChangeStatus.Saved, 2), saved);
        Assert.Equal(saved, await writer.ImportAsync(123, "Mix", [track], import.CommandId, ct));
        Assert.Equal(2, (await commands.GetByCommandIdAsync(import.CommandId, ct))!.PlaylistSavedCount);
        var playlist = Assert.Single(await playlists.GetByGuildAsync(123, ct));
        var target = new PlaylistMutationTarget(123, playlist.Id);
        var wrongGuild = new PlaylistMutationTarget(456, playlist.Id);
        Assert.Equal(TrackChangeStatus.PlaylistDoesNotExist, (await writer.AppendAsync(wrongGuild, track, null, ct)).Status);
        Assert.Equal(TrackChangeStatus.PlaylistDoesNotExist, await writer.RemoveAsync(wrongGuild, 1, ct));

        var repeated = await Task.WhenAll(
            writer.AppendAsync(target, track, add.CommandId, ct),
            writer.AppendAsync(target, track, add.CommandId, ct));
        Assert.All(repeated, result => Assert.Equal(TrackChangeStatus.Added, result.Status));
        Assert.Equal(3, (await playlists.GetTracksAsync(playlist.Id, ct)).Count);
        Assert.Equal(1, (await commands.GetByCommandIdAsync(add.CommandId, ct))!.PlaylistSavedCount);
        Assert.Equal(TrackChangeStatus.TrackLimitReached, (await writer.AppendAsync(target, track, null, ct)).Status);

        Assert.Equal(TrackChangeStatus.Removed, await writer.RemoveAsync(target, 2, ct));
        var attempts = await Task.WhenAll(
            writer.AppendAsync(target, track, null, ct),
            writer.AppendAsync(target, track, null, ct));
        Assert.Single(attempts, result => result.Status == TrackChangeStatus.Added);
        Assert.Single(attempts, result => result.Status == TrackChangeStatus.TrackLimitReached);

        await new GuildIdentityRepository(factory).UpsertPremiumAsync(123, true, DateTimeOffset.UtcNow.AddHours(1));
        var append = writer.AppendAsync(target, track with { TrackIdentifier = "last" }, null, ct);
        var remove = writer.RemoveAsync(target, 1, ct);
        await Task.WhenAll(append, remove);
        Assert.Equal(TrackChangeStatus.Added, (await append).Status);
        Assert.Equal(TrackChangeStatus.Removed, await remove);
        var tracks = await playlists.GetTracksAsync(playlist.Id, ct);
        Assert.Equal(new[] { 1, 2, 3 }, tracks.Select(item => item.OrderNumber));
        Assert.Equal("last", tracks.Last().TrackIdentifier);
        Assert.Equal(TrackChangeStatus.SongNotFound, await writer.RemoveAsync(target, 4, ct));
    }

    [Fact]
    public async Task QueueSnapshot_ConcurrentReplayAndConflictAreAtomicAndGuildScoped()
    {
        await using var postgresContainer = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgresContainer.StartAsync();
        var factory = await CreateDatabaseAsync(postgresContainer.GetConnectionString());
        var repository = new PlaylistSnapshotRepository(factory, Options.Create(new PlaylistOptions
        {
            MaxPlaylistsPerGuild = 1,
            MaxTracksPerPlaylist = 2
        }));
        var createPlaylistFromSnapshotUseCase = new CreatePlaylistFromSnapshotUseCase(repository);
        var getPlaylistSnapshotUseCase = new GetPlaylistSnapshotUseCase(repository);
        var ct = CancellationToken.None;
        var first = new SnapshotTrack(21, "first", "https://example.org/song");
        var second = first with { OccurrenceId = 12, Identifier = "second" };
        var snapshot = new PlaylistSnapshot(123, 42, "key", " Mix ", [first, second]);

        var oversized = await createPlaylistFromSnapshotUseCase.ExecuteAsync(snapshot with
        {
            Tracks = [first, second, first with { OccurrenceId = 31 }]
        }, ct);
        Assert.Equal("TrackLimitExceeded", oversized.ErrorCode);

        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE playlist_tracks ADD CONSTRAINT reject_snapshot CHECK (track_identifier <> 'reject')", ct);
        await Assert.ThrowsAsync<DbUpdateException>(() => createPlaylistFromSnapshotUseCase.ExecuteAsync(
            snapshot with { Tracks = [first, second with { Identifier = "reject" }] }, ct));
        Assert.Empty(await db.Playlists.ToListAsync(ct));

        var results = await Task.WhenAll(
            createPlaylistFromSnapshotUseCase.ExecuteAsync(snapshot, ct),
            createPlaylistFromSnapshotUseCase.ExecuteAsync(snapshot, ct));
        Assert.Equal(results[0], results[1]);
        var id = Assert.IsType<long>(results[0].PlaylistId);
        Assert.Single(await db.Playlists.ToListAsync(ct));
        var stored = await getPlaylistSnapshotUseCase.ExecuteAsync(123, id, null, ct);
        Assert.NotNull(stored);
        Assert.Equal("Mix", stored.Name);
        Assert.Equal(new[] { "first", "second" }, stored.Tracks.Select(track => track.TrackIdentifier));
        Assert.Null(await getPlaylistSnapshotUseCase.ExecuteAsync(456, id, null, ct));
        Assert.Equal(id, (await getPlaylistSnapshotUseCase.ExecuteAsync(123, null, "Mix", ct))!.PlaylistId);

        var conflict = await createPlaylistFromSnapshotUseCase.ExecuteAsync(snapshot with { Tracks = [second, first] }, ct);
        Assert.Equal("IdempotencyConflict", conflict.ErrorCode);
        var otherGuild = await createPlaylistFromSnapshotUseCase.ExecuteAsync(snapshot with { GuildId = 456 }, ct);
        Assert.NotNull(otherGuild.PlaylistId);
        Assert.NotEqual(id, otherGuild.PlaylistId);

        await db.Playlists.Where(item => item.Id == id).ExecuteDeleteAsync(ct);
        Assert.Equal(results[0], await createPlaylistFromSnapshotUseCase.ExecuteAsync(snapshot, ct));
        Assert.Null(await getPlaylistSnapshotUseCase.ExecuteAsync(123, id, null, ct));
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
        await dbContext.Database.ExecuteSqlRawAsync(PlaybackOutboxSchema.CreateV1);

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
