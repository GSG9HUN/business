using System.Globalization;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Contracts.Realtime;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.Models;
using MelodiasMario.Identity.Core.Users.UseCases;
using MelodiasMario.Identity.Persistence.Guilds;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Identity.Api;

/// <summary>Private operations for the authenticated mobile gateway. Identity derives IDs only from signed claims.</summary>
public static class IdentityEndpoints
{
    private const int MaximumRealtimeBatchSize = 250;

    /// <summary>
    /// Maps the identity endpoints for the application, including playback guild endpoints, authentication, user profile, and guild access operations.
    /// </summary>
    /// <param name="app">The web application to map the endpoints to.</param>
    public static void MapIdentityEndpoints(this WebApplication app)
    {
        app.MapPlaybackGuildEndpoints();
        app.MapGuildMembershipEndpoints();

        var ownerRoutes = app.MapGroup("/internal/v1/identity")
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(async (context, next) =>
            {
                var httpContext = context.HttpContext;
                httpContext.Response.Headers.CacheControl = "no-store";
                var issuers = httpContext.User.FindAll("iss").ToArray();

                if (issuers.Length != 1 || issuers[0].Value != "mobile-gateway")
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }

                return await next(context);
            });

        var serviceRoutes = ScopedRoutes(ownerRoutes, false, false);
        var userRoutes = ScopedRoutes(ownerRoutes, true, false);
        var guildRoutes = ScopedRoutes(ownerRoutes, true, true);

        serviceRoutes.MapPost("/requester-names", async Task<IResult> (
            RequesterNamesRequest request, IRequesterNameReader requesterNames, CancellationToken cancellationToken) =>
        {
            if (request.UserIds is not { Length: > 0 and <= IRequesterNameReader.BatchSize }
                || request.UserIds.Contains(0UL))
            {
                return Results.BadRequest();
            }

            var names = await requesterNames.GetNamesAsync(request.UserIds.Distinct().ToArray(), cancellationToken);
            return Results.Ok(new IdentityReply<IReadOnlyDictionary<ulong, string>>(names));
        });

        serviceRoutes.MapPost("/auth/start", async (
            StartDiscordLoginUseCase startDiscordLoginUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await startDiscordLoginUseCase.ExecuteAsync(cancellationToken);

            return new IdentityReply<string>(result);
        });

        serviceRoutes.MapPost("/realtime/guilds", async (
            ulong[] userIds,
            GuildRealtimeRevisionReader guildRealtimeRevisionReader,
            CancellationToken cancellationToken) =>
        {

            if (userIds.Length is 0 or > MaximumRealtimeBatchSize || userIds.Contains(0UL))
            {
                return Results.BadRequest();
            }

            var revisions = await guildRealtimeRevisionReader.ReadAsync(
                userIds.Distinct().ToArray(),
                cancellationToken
            );

            var response = revisions.ToDictionary(
                item => item.Key,
                item => new GuildRealtimeRevision(
                    item.Value.Version,
                    item.Value.PremiumGuilds,
                    item.Value.MembershipVersion
                )
            );

            return Results.Ok(response);
        });

        serviceRoutes.MapPost("/auth/callback", async (
            LoginCallback request,
            CompleteDiscordLoginUseCase completeDiscordLoginUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await completeDiscordLoginUseCase.ExecuteAsync(request.Code, request.State, cancellationToken);

            return new IdentityReply<string?>(result);
        });

        serviceRoutes.MapPost("/auth/exchange", async (
            SessionCredential request,
            ExchangeAuthTicketUseCase exchangeAuthTicketUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await exchangeAuthTicketUseCase.ExecuteAsync(request.Value, cancellationToken);

            return new IdentityReply<AuthSession?>(result);
        });

        serviceRoutes.MapPost("/auth/refresh", async (
            SessionCredential request,
            RefreshSessionUseCase refreshSessionUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await refreshSessionUseCase.ExecuteAsync(request.Value, cancellationToken);

            return new IdentityReply<AuthSession?>(result);
        });

        serviceRoutes.MapPost("/auth/logout", async (
            SessionCredential request,
            LogoutUseCase logoutUseCase,
            CancellationToken cancellationToken) =>
        {
            await logoutUseCase.ExecuteAsync(request.Value, cancellationToken);

            return new IdentityReply<bool>(true);
        });

        userRoutes.MapPost("/me", async (
            HttpContext httpContext,
            GetCurrentUserUseCase getCurrentUserUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await getCurrentUserUseCase.ExecuteAsync(UserId(httpContext), cancellationToken);

            return new IdentityReply<UserProfile?>(result);
        });

        userRoutes.MapPost("/profile", async (
            HttpContext httpContext,
            GetProfileUseCase getProfileUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await getProfileUseCase.ExecuteAsync(UserId(httpContext), cancellationToken);

            return new IdentityReply<ProfileDetails?>(result);
        });

        userRoutes.MapPost("/settings", async (
            HttpContext httpContext,
            ProfileSettingsPatch request,
            UpdateProfileSettingsUseCase updateProfileSettingsUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await updateProfileSettingsUseCase.ExecuteAsync(UserId(httpContext), request, cancellationToken);

            return new IdentityReply<ProfileSettingsUpdateResult>(result);
        });

        userRoutes.MapPost("/guilds", async (
            HttpContext httpContext,
            GetGuildsUseCase getGuildsUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await getGuildsUseCase.ExecuteAsync(UserId(httpContext), cancellationToken);

            return new IdentityReply<IReadOnlyList<GuildMembership>>(result);
        });

        guildRoutes.MapPost("/guilds/detail", async (
            HttpContext httpContext,
            GetGuildUseCase getGuildUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await getGuildUseCase.ExecuteAsync(UserId(httpContext), GuildId(httpContext), cancellationToken);

            return new IdentityReply<GuildLookupResult>(result);
        });

        guildRoutes.MapPost("/guilds/access", async (
            HttpContext httpContext,
            CheckGuildAccessUseCase checkGuildAccessUseCase,
            CancellationToken cancellationToken) =>
        {
            var result = await checkGuildAccessUseCase.ExecuteAsync(UserId(httpContext), GuildId(httpContext), cancellationToken);

            return new IdentityReply<GuildAccessStatus>(result);
        });
    }

    private static RouteGroupBuilder ScopedRoutes(RouteGroupBuilder ownerRoutes, bool requiresUser, bool requiresGuild)
    {
        var routes = ownerRoutes.MapGroup("");
        routes.AddEndpointFilter(async (context, next) =>
        {
            var httpContext = context.HttpContext;
            var caller = httpContext.User;
            var subjects = caller.FindAll("sub").ToArray();
            var hasGuildClaims = caller.HasClaim(claim => claim.Type is "actor_id" or "guild_id");
            var validScope = requiresGuild
                ? subjects.Length == 0 && InternalAuthentication.HasDelegatedGuild(caller, GuildId(httpContext))
                : !hasGuildClaims && (requiresUser
                    ? subjects.Length == 1 && UserId(httpContext) != 0
                    : subjects.Length == 0);

            if (!validScope)
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            return await next(context);
        });

        return routes;
    }

    private static ulong UserId(HttpContext httpContext)
    {
        var actorId = ReadId(httpContext, "actor_id");

        return actorId != 0
            ? actorId
            : ReadId(httpContext, "sub");
    }

    private static ulong GuildId(HttpContext httpContext)
    {
        return ReadId(httpContext, "guild_id");
    }

    private static ulong ReadId(HttpContext httpContext, string claimType)
    {
        var value = httpContext.User.FindFirst(claimType)?.Value;

        return ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0;
    }
}
