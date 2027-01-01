using System.Data.Common;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.Discovery.Api.Search.Models;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Search;

/// <summary>Handles search requests and maps responses to the HTTP contract.</summary>
internal static class SearchHandlers
{
    /// <summary>Reads the search picker preference.</summary>
    internal static Task<IResult> ReadPickerAsync(
        HttpContext http,
        ConfigureSearchPickerUseCase configureSearchPickerUseCase,
        CancellationToken ct
    )
    {
        return ConfigureAsync(http, null, configureSearchPickerUseCase, ct);
    }

    /// <summary>Updates the search picker preference.</summary>
    internal static Task<IResult> UpdatePickerAsync(
        HttpContext http,
        SearchPickerSetting setting,
        ConfigureSearchPickerUseCase configureSearchPickerUseCase,
        CancellationToken ct
    )
    {
        return ConfigureAsync(http, setting.Enabled, configureSearchPickerUseCase, ct);
    }

    /// <summary>Maps the configured provider capabilities without exposing application models.</summary>
    internal static async Task<IResult> GetCapabilitiesAsync(
        GetMusicSearchCapabilitiesUseCase getMusicSearchCapabilitiesUseCase,
        CancellationToken cancellationToken
    )
    {
        var capabilities = await getMusicSearchCapabilitiesUseCase.ExecuteAsync(cancellationToken);
        var replies = capabilities.Select(capability => new SearchCapabilityReply(
            capability.ProviderId,
            capability.SupportsTrackSearch,
            capability.SupportsPlaylistSearch,
            capability.CanEnqueue,
            capability.UnavailableReason,
            capability.SupportsPagination
        ));

        return Results.Ok(replies);
    }

    /// <summary>Converts a search page to the wire format, preserving optional values and provider order.</summary>
    internal static async Task<IResult> SearchAsync(
        SearchRequest request,
        SearchMusicUseCase searchMusicUseCase,
        CancellationToken cancellationToken
    )
    {
        var page = await searchMusicUseCase.ExecuteAsync(
            request.Provider,
            request.Kind,
            request.Query,
            request.PageToken,
            cancellationToken
        );
        var items = page.Results.Select(hit => new SearchItemReply(
            hit.Id,
            hit.ProviderId,
            hit.Kind,
            hit.Title,
            hit.Creator,
            hit.ThumbnailUrl,
            hit.DurationSeconds,
            hit.ItemCount,
            hit.CanonicalUrl,
            hit.CanEnqueue,
            hit.UnavailableReason
        ))
            .ToArray();

        return Results.Ok(new SearchPageReply(items, page.NextPageToken, page.IsLimited));
    }

    /// <summary>Restricts picker configuration to the delegated playback user.</summary>
    private static async Task<IResult> ConfigureAsync(HttpContext http, bool? enabled,
        ConfigureSearchPickerUseCase configureSearchPickerUseCase, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;
        var subjects = http.User.FindAll(JwtRegisteredClaimNames.Sub).ToArray();

        if (!http.User.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.Playback)
            || subjects.Length != AppConstants.SingleValueCount
            || http.User.HasClaim(claim => claim.Type is InternalTokenIssuer.GuildClaim or InternalTokenIssuer.ActorClaim)
            || !ulong.TryParse(subjects[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId)
            || userId == AppConstants.InvalidId)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var value = await configureSearchPickerUseCase.ExecuteAsync(userId, enabled, ct);
            return Results.Ok(new SearchPickerSetting(value));
        }
        catch (Exception exception) when (!ct.IsCancellationRequested && exception is DbException or TimeoutException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
