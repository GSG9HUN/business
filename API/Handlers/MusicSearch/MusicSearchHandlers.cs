using API.Services.MusicSearch;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.MobileGateway.Features.Search.Responses;
using HttpResults = Microsoft.AspNetCore.Http.Results;
using GatewaySearch = MelodiasMario.MobileGateway.Features.Search.MusicSearchHandlers;
using MusicSearchException = MelodiasMario.Discovery.Core.Search.MusicSearchException;

namespace API.Handlers.MusicSearch;

/// <summary>Authorize in the active host and project provider data onto the gateway wire contract.</summary>
public static class MusicSearchHandlers
{
    public static Task<IResult> GetCapabilitiesAsync(HttpContext context, IMobileAppUserRepository users,
        IMusicSearchService service, CancellationToken cancellationToken) =>
        AuthorizedAsync(context, users, async () =>
        {
            var capabilities = await service.GetCapabilitiesAsync(cancellationToken);
            return HttpResults.Ok(capabilities.Select(item => new MusicSearchCapabilityResponse(item.ProviderId,
                item.SupportsTrackSearch, item.SupportsPlaylistSearch, item.CanEnqueue, item.UnavailableReason, item.SupportsPagination)));
        }, cancellationToken);

    public static Task<IResult> SearchAsync(HttpContext context, IMobileAppUserRepository users,
        IMusicSearchService service, CancellationToken cancellationToken) =>
        AuthorizedAsync(context, users, () => GatewaySearch.SearchAsync(context, async (provider, kind, query, pageToken, token) =>
        {
            var response = await service.SearchAsync(provider, kind, query, pageToken, token);
            var results = response.Results.Select(item => new MusicSearchResultResponse(item.Id, item.ProviderId, item.Kind,
                item.Title, item.Creator, item.ThumbnailUrl, item.DurationSeconds, item.ItemCount, item.CanonicalUrl,
                item.CanEnqueue, item.UnavailableReason)).ToArray();
            return new MusicSearchResponse(results, response.NextPageToken, response.IsLimited);
        }, cancellationToken), cancellationToken);

    private static async Task<IResult> AuthorizedAsync(HttpContext context, IMobileAppUserRepository users,
        Func<Task<IResult>> operation, CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (_, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = "no-store";
        try
        {
            return await operation();
        }
        catch (MusicSearchException exception)
        {
            return GatewaySearch.Failure(context, exception.Code, exception.Message, exception.StatusCode, exception.RetryAfterSeconds);
        }
    }
}
