using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Contracts.Owner.V1.Constants;
using MelodiasMario.Playback.Host.Owner;

namespace MelodiasMario.Playback.Host.BotCommands;

/// <summary>Maps playback command routes to their handlers and filters.</summary>
public static partial class PlaybackCommandEndpoints
{
    private const string CommandIdRoute = "/{id}";

    /// <summary>Maps authenticated command and event operations.</summary>
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup(PlaybackCommandRoutes.Root)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(PlaybackResponseFilters.NoStoreAsync);
        group.MapPost(PlaybackCommandRoutes.Commands, PlaybackCommandHandlers.SubmitAsync);
        group.MapGet(PlaybackCommandRoutes.Commands + CommandIdRoute, PlaybackCommandHandlers.StatusAsync);
        group.MapGet(PlaybackCommandRoutes.Events, PlaybackCommandHandlers.PollAsync);
    }
}
