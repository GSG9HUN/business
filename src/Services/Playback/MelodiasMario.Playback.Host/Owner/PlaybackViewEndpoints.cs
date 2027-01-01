using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Maps playback view routes to their handlers and filters.</summary>
public static partial class PlaybackViewEndpoints
{
    private const string ViewsRoute = "/internal/v1/playback/views";
    private const string ReadRoute = "/read";
    private const string TracksRoute = "/tracks";
    private const string EffectsRoute = "/effects/{guildId}";
    private const string StateRoute = "/state/{guildId}";
    private const string PresetsRoute = "/presets/{guildId}";
    private const string QueueRoute = "/queue/{guildId}";
    private const string DisplayRoute = "/display/{guildId}";
    private const string SelectionRoute = "/selection";
    private const string PresenceRoute = "/presence";
    private const string SettingsRoute = "/settings/{guildId}";
    private const string CaptureRoute = "/capture";
    private const string RepeatRoute = "/repeat";

    /// <summary>Maps authenticated owner reads and delegated mutations.</summary>
    public static void Map(WebApplication app)
    {
        var views = app.MapGroup(ViewsRoute)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(PlaybackResponseFilters.NoStoreAsync);
        var reads = views.MapGroup(ReadRoute)
            .AddEndpointFilter(PlaybackViewFilters.AuthorizeReadAsync);
        reads.MapPost(TracksRoute, PlaybackViewHandlers.Tracks);
        reads.MapGet(EffectsRoute, PlaybackViewHandlers.EffectsAsync);
        reads.MapGet(StateRoute, PlaybackViewHandlers.StateAsync);
        reads.MapGet(PresetsRoute, PlaybackViewHandlers.PresetsAsync);
        reads.MapGet(QueueRoute, PlaybackViewHandlers.QueueAsync);
        reads.MapGet(DisplayRoute, PlaybackViewHandlers.DisplayAsync);
        reads.MapPost(SelectionRoute, PlaybackViewHandlers.SelectionAsync);
        reads.MapPost(PresenceRoute, PlaybackViewHandlers.PresenceAsync);
        views.MapGet(SettingsRoute, PlaybackViewHandlers.SettingsAsync);
        views.MapPost(CaptureRoute, PlaybackViewHandlers.CaptureAsync);
        views.MapPut(RepeatRoute, PlaybackViewHandlers.RepeatAsync);
    }
}
