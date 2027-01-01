using MelodiasMario.Identity.Api.Models;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Contracts.Realtime;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users.UseCases;

namespace MelodiasMario.Identity.Api;

/// <summary>Handles identity requests and maps responses to the HTTP contract.</summary>
internal static class IdentityHandlers
{
    /// <summary>Looks up display names for a validated requester batch.</summary>
    internal static async Task<IResult> RequesterNamesAsync(
        RequesterNamesRequest request,
        UserBatchQueries userBatchQueries,
        CancellationToken cancellationToken
    )
    {
        var names = await userBatchQueries.GetNamesAsync(request.UserIds, cancellationToken);

        return names is null ? Results.BadRequest() : Results.Ok(new IdentityReply<IReadOnlyDictionary<ulong, string>>(names));
    }

    /// <summary>Begins the Discord login flow.</summary>
    internal static async Task<IdentityReply<string>> StartAsync(
        StartDiscordLoginUseCase startDiscordLoginUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await startDiscordLoginUseCase.ExecuteAsync(cancellationToken);

        return new IdentityReply<string>(result);
    }

    /// <summary>Reads the latest guild revisions for the requested users.</summary>
    internal static async Task<IResult> GuildRevisionsAsync(
        ulong[] userIds,
        UserBatchQueries userBatchQueries,
        CancellationToken cancellationToken
    )
    {
        var revisions = await userBatchQueries.GetRevisionsAsync(userIds, cancellationToken);

        if (revisions is null)
        {
            return Results.BadRequest();
        }

        var response = revisions.ToDictionary(
            item => item.Key,
            item => new GuildRealtimeRevision(
                item.Value.Version,
                item.Value.PremiumGuilds,
                item.Value.MembershipVersion
            )
        );

        return Results.Ok(response);
    }

    /// <summary>Completes the Discord login callback.</summary>
    internal static async Task<IdentityReply<string?>> CallbackAsync(
        LoginCallback request,
        CompleteDiscordLoginUseCase completeDiscordLoginUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await completeDiscordLoginUseCase.ExecuteAsync(request.Code, request.State, cancellationToken);

        return new IdentityReply<string?>(result);
    }

    /// <summary>Exchanges a login ticket for a session.</summary>
    internal static async Task<IdentityReply<SessionReply?>> ExchangeAsync(
        SessionCredential request,
        ExchangeAuthTicketUseCase exchangeAuthTicketUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await exchangeAuthTicketUseCase.ExecuteAsync(request.Value, cancellationToken);

        return new IdentityReply<SessionReply?>(result.ToReply());
    }

    /// <summary>Renews a session with its refresh token.</summary>
    internal static async Task<IdentityReply<SessionReply?>> RefreshAsync(
        SessionCredential request,
        RefreshSessionUseCase refreshSessionUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await refreshSessionUseCase.ExecuteAsync(request.Value, cancellationToken);

        return new IdentityReply<SessionReply?>(result.ToReply());
    }

    /// <summary>Revokes the requested session.</summary>
    internal static async Task<IdentityReply<bool>> LogoutAsync(
        SessionCredential request,
        LogoutUseCase logoutUseCase,
        CancellationToken cancellationToken
    )
    {
        await logoutUseCase.ExecuteAsync(request.Value, cancellationToken);

        return new IdentityReply<bool>(true);
    }

    /// <summary>Reads the authenticated user.</summary>
    internal static async Task<IdentityReply<UserReply?>> CurrentUserAsync(
        HttpContext httpContext,
        GetCurrentUserUseCase getCurrentUserUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await getCurrentUserUseCase.ExecuteAsync(IdentityClaims.UserId(httpContext), cancellationToken);

        return new IdentityReply<UserReply?>(result?.ToReply());
    }

    /// <summary>Reads the authenticated profile.</summary>
    internal static async Task<IdentityReply<ProfileReply?>> ProfileAsync(
        HttpContext httpContext,
        GetProfileUseCase getProfileUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await getProfileUseCase.ExecuteAsync(IdentityClaims.UserId(httpContext), cancellationToken);

        return new IdentityReply<ProfileReply?>(result.ToReply());
    }

    /// <summary>Applies profile settings to the authenticated user.</summary>
    internal static async Task<IdentityReply<SettingsUpdateReply>> SettingsAsync(
        HttpContext httpContext,
        SettingsChange request,
        UpdateProfileSettingsUseCase updateProfileSettingsUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await updateProfileSettingsUseCase.ExecuteAsync(
            IdentityClaims.UserId(httpContext),
            request.ToPatch(),
            cancellationToken
        );

        return new IdentityReply<SettingsUpdateReply>(result.ToReply());
    }

    /// <summary>Lists memberships for the authenticated user.</summary>
    internal static async Task<IdentityReply<IReadOnlyList<GuildReply>>> GuildsAsync(
        HttpContext httpContext,
        GetGuildsUseCase getGuildsUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await getGuildsUseCase.ExecuteAsync(IdentityClaims.UserId(httpContext), cancellationToken);

        var memberships = result.Select(IdentityPayloadMapper.ToReply)
            .ToArray();

        return new IdentityReply<IReadOnlyList<GuildReply>>(memberships);
    }

    /// <summary>Reads the delegated guild for the authenticated actor.</summary>
    internal static async Task<IdentityReply<GuildDetailReply>> GuildDetailAsync(
        HttpContext httpContext,
        GetGuildUseCase getGuildUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await getGuildUseCase.ExecuteAsync(
            IdentityClaims.UserId(httpContext),
            IdentityClaims.GuildId(httpContext),
            cancellationToken
        );

        return new IdentityReply<GuildDetailReply>(result.ToReply());
    }

    /// <summary>Checks the delegated actor’s access to the guild.</summary>
    internal static async Task<IdentityReply<int>> GuildAccessAsync(
        HttpContext httpContext,
        CheckGuildAccessUseCase checkGuildAccessUseCase,
        CancellationToken cancellationToken
    )
    {
        var result = await checkGuildAccessUseCase.ExecuteAsync(
            IdentityClaims.UserId(httpContext),
            IdentityClaims.GuildId(httpContext),
            cancellationToken
        );

        return new IdentityReply<int>((int)result);
    }
}
