using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Search;

/// <summary>Maps search routes to their handlers and filters.</summary>
public static class SearchEndpoints
{
    private const string SearchRoute = "/internal/v1/guilds/{guildId}/music-search";
    private const string CapabilitiesRoute = "/capabilities";
    private const string PickerRoute = "/internal/v1/me/search-picker";

    /// <summary>Exposes search projections to the authorized gateway.</summary>
    public static void MapDiscoverySearch(this WebApplication app)
    {
        var search = app.MapGroup(SearchRoute)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(SearchFilters.AuthorizeSearchAsync);

        search.MapGet(CapabilitiesRoute, SearchHandlers.GetCapabilitiesAsync);
        search.MapPost("", SearchHandlers.SearchAsync);
    }

    /// <summary>Maps the search routes.</summary>
    public static void MapSearchPicker(this WebApplication app)
    {
        var picker = app.MapGroup(PickerRoute)
            .RequireAuthorization(InternalAuthentication.Policy);
        picker.MapGet("", SearchHandlers.ReadPickerAsync);
        picker.MapPut("", SearchHandlers.UpdatePickerAsync);
    }
}
