using System.Security.Cryptography;
using System.Text.Json;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Host.Security;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

/// <summary>Uses the real signed HTTP routes and pauses a command at the storage boundary before execution.</summary>
internal sealed class GuildSettingsFixture : IAsyncDisposable
{
    internal const string CommandKey = "settings-retry";
    internal const string SettingsPath = "/api/guilds/123/music-settings";
    internal static readonly GuildSettingsAccess Manager = new("test", true, [new("55", "DJ")]);

    internal Mock<IGuildSettingsAccess> Discord { get; } = new(MockBehavior.Strict);
    internal Mock<IGuildRepository> Premium { get; } = new(MockBehavior.Strict);
    internal Mock<IMusicSettingsRepository> Settings { get; } = new(MockBehavior.Strict);
    internal Mock<IBotControlCommandsRepository> Commands { get; } = new(MockBehavior.Strict);
    internal HttpClient Http { get; private set; } = null!;

    private BotControlCommandRecord? _pending;
    private WebApplication? _identity;
    private WebApplication? _playback;
    private WebApplication? _gateway;

    internal static async Task<GuildSettingsFixture> StartAsync()
    {
        var fixture = new GuildSettingsFixture();
        try
        {
            fixture._identity = await IdentityOwnerFixture.StartAsync(guildRepository: fixture.Premium.Object);
            fixture._playback = await fixture.StartPlaybackAsync(fixture._identity);
            fixture._gateway = await MobileGatewayFixture.StartAsync(
                _ => throw new InvalidOperationException("Unexpected owner request."), fixture._playback, identity: fixture._identity);
            fixture.Http = MobileGatewayFixture.Authorized(fixture._gateway);
            fixture.Http.DefaultRequestHeaders.Add("Idempotency-Key", CommandKey);
            return fixture;
        }
        catch
        {
            await fixture.DisposeAsync();
            throw;
        }
    }

    internal void ExpectCommand(GuildSettingsChange change, bool generatedKey = false)
    {
        var command = new BotControlCommandRecord("id", 123, 42, "guild_settings", BotControlCommandState.Pending,
            JsonSerializer.Serialize(change), null, DateTimeOffset.UtcNow, null, null, null);
        Commands.Setup(repository => repository.EnqueueOnceAsync(123, 42, "guild_settings", command.PayloadJson,
            It.Is<string>(key => generatedKey ? IsGeneratedKey(key) : key == CommandKey), It.IsAny<CancellationToken>()))
            .Callback(() => _pending = command)
            .ReturnsAsync(command);
    }

    private static bool IsGeneratedKey(string key) => Guid.TryParseExact(key, "N", out _);

    internal Task<string?> ExecutePendingAsync(
        Func<bool, CancellationToken, Task<string?>>? setPersistentAsync = null, Action<ulong>? invalidateAutoplay = null)
    {
        Assert.Single(Commands.Invocations);
        var command = Assert.IsType<BotControlCommandRecord>(_pending);
        var change = JsonSerializer.Deserialize<GuildSettingsChange>(command.PayloadJson!)!;
        var updateGuildSettingsUseCase = _playback!.Services.GetRequiredService<UpdateGuildSettingsUseCase>();
        return updateGuildSettingsUseCase.ExecuteAsync(command.GuildId, command.UserId,
            change, setPersistentAsync, invalidateAutoplay, CancellationToken.None);
    }

    private async Task<WebApplication> StartPlaybackAsync(WebApplication identity)
    {
        Discord.Setup(discord => discord.ReadAsync(123, 42, It.IsAny<CancellationToken>())).ReturnsAsync(Manager);
        var voice = new Mock<IPersistentVoiceRepository>(MockBehavior.Strict);
        voice.Setup(repository => repository.GetTwentyFourSevenSettingsAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TwentyFourSevenSettingsRecord(true, 1, 2));
        Settings.Setup(repository => repository.GetAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GuildMusicControlSettingsRecord(true, ulong.MaxValue));
        Settings.Setup(repository => repository.GetAutoplayAsync(123, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var config = builder.Configuration;
        config["InternalAuth:Enabled"] = "true";
        config["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        config["InternalClients:identity:Key"] = identity.Configuration["InternalAuth:Callers:playback"];
        config["InternalClients:identity:BaseAddress"] = "https://identity.invalid";
        config["ConnectionStrings:Playback"] = "Host=unused.invalid;Database=playback_db;Username=playback_runtime";
        var services = builder.Services;
        PlaybackCommandEndpoints.Register(services, config, InternalRequestAuthentication.Register(services, config));
        services.AddSingleton(Commands.Object);
        services.AddPlaybackIdentityClient(config);
        services.AddHttpClient(IdentityClientRegistration.ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => identity.GetTestServer().CreateHandler());
        services.AddSingleton(Discord.Object);
        services.AddSingleton(voice.Object);
        services.AddSingleton(Settings.Object);
        services.AddSingleton<SkipVoting>();
        services.AddSingleton<UpdateGuildSettingsUseCase>();
        services.AddSingleton<IGuildSettingsReader, GetGuildSettingsUseCase>();
        services.AddSingleton(Mock.Of<IPlaybackView>(MockBehavior.Strict));
        services.AddSingleton(Mock.Of<IQueueView>(MockBehavior.Strict));
        services.AddSingleton(Mock.Of<IGuildStatusReader>(MockBehavior.Strict));

        var app = builder.Build();
        PlaybackViewEndpoints.Map(app);
        PlaybackCommandEndpoints.Map(app);
        await app.StartAsync();
        return app;
    }

    public async ValueTask DisposeAsync()
    {
        Http?.Dispose();
        foreach (var app in new[] { _gateway, _playback, _identity })
        {
            if (app is not null)
            {
                await app.DisposeAsync();
            }
        }
    }
}
