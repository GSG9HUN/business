using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands.UseCases;
using MelodiasMario.Playback.Host.Constants;
using MelodiasMario.Playback.Persistence.Database;

namespace MelodiasMario.Playback.Host.BotCommands;

/// <summary>Registers the dependencies required by the playback command routes.</summary>
public static partial class PlaybackCommandEndpoints
{
    /// <summary>Connects command and event operations to the owner database.</summary>
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString(PlaybackConfiguration.ConnectionName)
            ?? throw new InvalidOperationException("Missing Playback connection string.");

        services.AddPlaybackCommandStorage(connection)
            .AddScoped<SubmitBotCommandUseCase>()
            .AddScoped<GetBotCommandStatusUseCase>()
            .AddScoped<IPlaybackCommandBridge, PlaybackCommandBridge>();
    }
}
