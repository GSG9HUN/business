using System.Text.Json;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.BotCommands.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Realtime;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class PlaybackOutboxTests(PlaybackDatabaseFixture database) : IClassFixture<PlaybackDatabaseFixture>
{
    [Fact]
    public async Task DuplicateSubmissionAndCompetingClaimsPublishExactlyOneTransitionEach()
    {
        var repository = database.Get<IBotControlCommandsRepository>();
        var submit = new SubmitBotCommandUseCase(repository);
        var status = new GetBotCommandStatusUseCase(repository);
        var eventReader = new PlaybackEventReader<PlaybackDbContext>(database.Get<IDbContextFactory<PlaybackDbContext>>());
        var bridge = new PlaybackCommandBridge(submit, status, eventReader);
        var request = new SubmitBotCommand(ulong.MaxValue, 42, "seek", "{}", "retry");
        var commands = await Task.WhenAll(bridge.SubmitAsync(request, default), bridge.SubmitAsync(request, default));
        var id = commands[0].CommandId;
        Assert.Equal(id, commands[1].CommandId);
        await Assert.ThrowsAsync<CommandKeyConflictException>(() => bridge.SubmitAsync(request with { PayloadJson = """{"positionSeconds":5}""" }, default));
        await Assert.ThrowsAsync<CommandAccessDeniedException>(() => bridge.StatusAsync(id, 43, default));
        Assert.Null(await bridge.StatusAsync("missing", 42, default));
        Assert.Equal(id, (await bridge.SubmitAsync(request with
        {
            PayloadJson = "{ }"
        }, default)).CommandId);
        Assert.Equal("Pending", (await bridge.StatusAsync(id, 42, default))!.State);

        var claims = await Task.WhenAll(repository.ClaimNextPendingAsync(default), repository.ClaimNextPendingAsync(default));
        Assert.Equal(id, Assert.Single(claims, item => item is not null)!.CommandId);
        await repository.MarkDoneAsync(id, "{}", default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.MarkFailedAsync(id, "late", null, default));
        Assert.Equal("Done", (await bridge.SubmitAsync(request, default)).State);

        // No LISTEN connection exists. Polling still sees the exact historical transitions.
        var page = await bridge.PollAsync(request.GuildId, 0, default);
        Assert.Equal(3, page.Head);
        Assert.Equal(new long[] { 1, 2, 3 }, page.Events.Select(item => item.Version));
        Assert.Equal(new[] { "Pending", "Started", "Done" }, page.Events.Select(item => item.Command!.State));
        Assert.Equal(3, page.Events.Select(item => item.EventId).Distinct().Count());
        Assert.Empty((await bridge.PollAsync(7, 0, default)).Events);
        Assert.Empty((await bridge.PollAsync(request.GuildId, page.Head, default)).Events);
        Assert.NotEqual(id, (await bridge.SubmitAsync(request with
        {
            UserId = 43
        }, default)).CommandId);
        Assert.NotEqual(id, (await bridge.SubmitAsync(request with
        {
            Type = "play"
        }, default)).CommandId);
    }

    [Fact]
    public async Task OutboxFailureRollsBackQueueWriteAndVersion()
    {
        await using var db = await database.OpenAsync();
        await database.ExecuteAdminAsync(
            "ALTER TABLE playback_outbox ADD CONSTRAINT reject_test_guild CHECK (guild_id <> 818)");
        await Assert.ThrowsAsync<PostgresException>(() =>
            database.Queue.EnqueueManyAsync(818, [new("rejected", null, null, null)]));
        Assert.Empty(await database.Queue.GetQueuedItemsAsync(818));
        Assert.Equal(0, (await OutboxRepository.ReadAsync(db, 818, 0, default)).Head);
        await database.ExecuteAdminAsync("ALTER TABLE playback_outbox DROP CONSTRAINT reject_test_guild");
        await database.Queue.EnqueueManyAsync(818, [new("saved", null, null, null)]);
        var page = await OutboxRepository.ReadAsync(db, 818, 0, default);
        Assert.Equal(1, page.Head);
        Assert.Equal("queue_updates", Assert.Single(page.Events).Channel);
    }

    [Fact]
    public async Task VolumeChangesPreserveTheirCommittedValuesAndStreamVersions()
    {
        const ulong guildId = 819;

        var repository = database.Get<IPlaybackStateRepository>();

        await repository.SetVolumePercentAsync(guildId, 40);
        await repository.SetVolumePercentAsync(guildId, 60);
        await repository.SetVolumePercentAsync(guildId, 80);

        await using var db = await database.OpenAsync();

        var page = await OutboxRepository.ReadAsync(db, guildId, 0, default);

        var volumeEvents = page.Events
            .Where(entry => entry.EventName == PlaybackEventNames.VolumeChanged)
            .ToArray();

        Assert.Equal(3, volumeEvents.Length);

        Assert.Equal(new long?[] { 1, 2, 3 }, volumeEvents.Select(entry => entry.StreamVersion));

        var values = volumeEvents.Select(entry =>
        {
            Assert.NotNull(entry.PayloadJson);

            using var document = JsonDocument.Parse(entry.PayloadJson!);

            return document.RootElement.GetProperty("volumePercent").GetInt32();
        }).ToArray();

        Assert.Equal(new[] { 40, 60, 80 }, values);
    }
}
