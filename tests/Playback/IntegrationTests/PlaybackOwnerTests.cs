using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.Owner.V1;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Host.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using RepeatChangeResult = MelodiasMario.MobileGateway.Clients.Models.RepeatChangeResult;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Playback;

[Trait("Category", "Integration")]
public sealed class PlaybackOwnerTests
{
    [Fact]
    public async Task IsolatedOwnerPreservesHistoricalIdsAttemptsAndPlaybackAcrossRestart()
    {
        await using var container = new PostgreSqlBuilder("postgres:16-alpine").WithDatabase("playback_db").Build();
        await container.StartAsync();
        var admin = container.GetConnectionString();
        await ExerciseAsync(admin);
    }

    private static async Task ExerciseAsync(string admin)
    {
        var runtime = new NpgsqlConnectionStringBuilder(admin)
        {
            Username = "playback_runtime",
            Password = "only-for-this-container"
        }.ConnectionString;
        await using var db = new NpgsqlConnection(admin);
        await db.OpenAsync();
        async Task RunAsync(string sql)
        {
            await using var command = new NpgsqlCommand(sql, db);
            await command.ExecuteNonQueryAsync();
        }

        static string Script(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "PlaybackSql", name + ".sql"));
        await RunAsync("CREATE ROLE playback_runtime LOGIN PASSWORD 'only-for-this-container'");
        await RunAsync(Script("001_initial_schema"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => PlaybackLease.AcquireAsync(runtime, default));
        await using var restricted = new NpgsqlConnection(runtime);
        await restricted.OpenAsync();
        await using var premature = new NpgsqlCommand("SELECT * FROM guild_playback_state", restricted);
        var deniedBeforeGrants = await Assert.ThrowsAsync<PostgresException>(() => premature.ExecuteReaderAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, deniedBeforeGrants.SqlState);
        await RunAsync(Script("grant_runtime"));
        await RunAsync(Script("002_realtime_payload"));
        await RunAsync(Script("003_lavalink_owner"));
        await RunAsync(Script("004_command_origin"));
        await RunAsync(Script("005_operation_origin"));
        await Assert.ThrowsAsync<PostgresException>(() => RunAsync(Script("grant_runtime")));
        await using var tamper = new NpgsqlCommand("DELETE FROM playback_schema_migrations", restricted);
        var deniedHistoryChange = await Assert.ThrowsAsync<PostgresException>(() => tamper.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, deniedHistoryChange.SqlState);
        await RunAsync(Script("state"));
        await RunAsync("UPDATE bot_control_commands SET status=3,completed_at_utc=now() WHERE command_id='in-flight'");
        await using var sequence = new NpgsqlCommand("SELECT nextval(pg_get_serial_sequence('guild_queue_item','id'))", restricted);
        Assert.Equal(901L, await sequence.ExecuteScalarAsync());

        Guid attempt;
        await using (var lease = await PlaybackLease.AcquireAsync(runtime, default))
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => PlaybackLease.AcquireAsync(runtime, default));
            var previous = await lease.ReadNodeAsync(default);
            var owner = new MelodiasMario.Playback.Infrastructure.Lavalink.Connections.NodeSession(new Uri("http://node"), "session");
            await lease.CommitNodeAsync(previous.Item1, owner, default);
            Assert.Equal(owner, (await lease.ReadNodeAsync(default)).Item2);
            await Assert.ThrowsAsync<InvalidOperationException>(() => lease.CommitNodeAsync(previous.Item1, owner, default));
            await using var first = await StartAsync(runtime);
            var view = first.Services.GetRequiredService<PlaybackOwnerClient>();
            var snapshot = await view.StateAsync(42, default);
            Assert.Equal("track", snapshot.CurrentTrackIdentifier);
            Assert.Equal(29, snapshot.PositionSeconds);
            Assert.Contains("test", (await view.PresetsAsync(42, 10, default)).Names);
            Assert.Equal(12, Assert.Single(await view.GetDisplayItemsAsync(42)).Id);
            Assert.Empty(await view.GetSnapshotItemsAsync(42, [13], default));
            Assert.Equal("Listening", (await view.GetByGuildIdsAsync([42, 43]))[42].ConnectedVoiceChannelName);
            Assert.True((await view.GetGuildSettingsAsync(42, 19, default)).Persistent);
            Assert.Equal(RepeatChangeResult.Invalid, await view.SetRepeatAsync(42, 19, "bad", default));
            Assert.Equal(RepeatChangeResult.TrackEnabled, await view.SetRepeatAsync(42, 19, "one", default));
            Assert.Equal(RepeatChangeResult.TrackEnabled, await view.SetRepeatAsync(42, 19, "one", default));
            attempt = Assert.Single(await first.Services.GetRequiredService<IQueueRepository>().GetPendingStartsAsync(43)).OperationId;
            using var http = new HttpClient { BaseAddress = new Uri(first.Urls.Single()) };
            const string root = "/internal/v1/playback/views/";
            using var anonymous = await http.GetAsync(root + "read/state/42");
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            var settings = InternalClientSettings.Read(first.Configuration, "mobile-gateway", "playback");
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(new InternalActor(19, 43)));
            using var mismatch = await http.PutAsJsonAsync(root + "repeat", new RepeatRequest(42, 19, "none"));
            Assert.Equal(HttpStatusCode.Forbidden, mismatch.StatusCode);
            using var delegated = await http.GetAsync(root + "read/state/42");
            Assert.Equal(HttpStatusCode.Forbidden, delegated.StatusCode);
            await first.StopAsync();
        }

        await using var next = await PlaybackLease.AcquireAsync(runtime, default);
        await using var second = await StartAsync(runtime);
        var client = second.Services.GetRequiredService<PlaybackOwnerClient>();
        Assert.True((await client.StateAsync(42, default)).IsRepeating);
        Assert.Equal(13, Assert.Single(await client.GetQueuedItemsAsync(43)).Id);
        Assert.Equal(attempt, Assert.Single(await second.Services.GetRequiredService<IQueueRepository>().GetPendingStartsAsync(43)).OperationId);
        using var scope = second.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<PlaybackCommandClient>();
        Assert.Equal("Done", (await commands.StatusAsync("history", 19, default))!.State);
        var denied = await Assert.ThrowsAsync<HttpRequestException>(() => commands.StatusAsync("history", 20, default));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Null(await commands.StatusAsync("missing", 19, default));
        Assert.True((await commands.PollAsync(42, 0, default)).Head > 1);
        await second.StopAsync();
        await RunAsync("REVOKE UPDATE ON bot_control_commands FROM playback_runtime");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await Assert.ThrowsAsync<InvalidOperationException>(() => next.WatchAsync(deadline.Token));
    }

    private static async Task<WebApplication> StartAsync(string connection)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Callers:mobile-gateway"] = key,
            ["ConnectionStrings:Playback"] = connection,
            ["InternalClients:AllowInsecureHttp"] = "true",
            ["InternalClients:playback:Key"] = key
        });
        var services = builder.Services;
        services.AddPlaybackStorage(connection);
        services.AddSingleton<IQueueView>(provider => provider.GetRequiredService<IQueueRepository>());
        services.AddSingleton<IGuildStatusReader>(provider => provider.GetRequiredService<IGuildBotStatusRepository>());
        services.AddSingleton<IGuildSettingsReader, GetGuildSettingsUseCase>();
        services.AddSingleton<IGuildSettingsAccess, DiscordPermissions>();
        InternalRequestAuthentication.Register(services, builder.Configuration);
        PlaybackCommandEndpoints.Register(services, builder.Configuration);
        services.AddHttpClient("PlaybackCommands", http =>
            http.BaseAddress = new Uri(builder.Configuration["InternalClients:playback:BaseAddress"]!));
        services.AddSingleton(provider => new PlaybackOwnerTransport(provider.GetRequiredService<IHttpClientFactory>(),
            InternalClientSettings.Read(builder.Configuration, "mobile-gateway", "playback")));
        services.AddSingleton<PlaybackOwnerClient>();
        services.AddScoped(provider => new PlaybackCommandClient(provider.GetRequiredService<IHttpClientFactory>().CreateClient("PlaybackCommands"),
            InternalClientSettings.Read(builder.Configuration, "mobile-gateway", "playback")));
        PlaybackViewEndpoints.Register(services);
        var app = builder.Build();
        PlaybackCommandEndpoints.Map(app);
        PlaybackViewEndpoints.Map(app);
        await app.StartAsync();
        builder.Configuration["InternalClients:playback:BaseAddress"] = app.Urls.Single();
        return app;
    }

    private sealed class DiscordPermissions : IGuildSettingsAccess
    {
        public Task<GuildSettingsAccess> ReadAsync(ulong guildId, ulong userId, CancellationToken cancellationToken) =>
            Task.FromResult(new GuildSettingsAccess("Test guild", true, []));
    }
}
