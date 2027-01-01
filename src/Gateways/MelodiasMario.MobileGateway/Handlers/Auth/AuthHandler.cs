using MelodiasMario.MobileGateway.Public.Errors;
using MelodiasMario.MobileGateway.Public.Mapping;
using MelodiasMario.MobileGateway.Public.Requests.Auth;
using MelodiasMario.MobileGateway.Public.Responses.Auth;
using MelodiasMario.MobileGateway.Public.Results;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Auth;

/// <summary>Handles the mobile Discord sign-in flow and session lifecycle.</summary>
public static class AuthHandler
{
    public static async Task<IResult> DiscordStart(
        IdentityClient identity,
        CancellationToken cancellationToken = default)
    {
        var authorizeUrl = await identity.StartDiscordLoginAsync(cancellationToken);
        var result = ApiResult<object>.Ok(new
        {
            AuthorizeUrl = authorizeUrl
        });

        return DomainToHttpMapper.ToHttpResult(result);
    }

    public static async Task<IResult> DiscordCallback(
        string code,
        string state,
        IdentityClient identity,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var ticket = await identity.CompleteDiscordLoginAsync(code, state, cancellationToken);

        if (ticket is null)
        {
            var result = ApiResult<object>.Fail(ApiErrorCode.InvalidInput, "Invalid OAuth state.");

            return DomainToHttpMapper.ToHttpResult(result);
        }

        var redirectUri = configuration["DISCORD_OAUTH_ANDROID_REDIRECT_URI"];

        return HttpResults.Redirect($"{redirectUri}?ticket={Uri.EscapeDataString(ticket)}");
    }

    public static async Task<IResult> Exchange(
        ExchangeRequest request,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        var session = await identity.ExchangeAuthTicketAsync(request.Ticket, cancellationToken);

        return ToSessionResult(session);
    }

    public static async Task<IResult> Refresh(
        RefreshRequest request,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        var session = await identity.RefreshSessionAsync(request.RefreshToken, cancellationToken);

        return ToSessionResult(session);
    }

    public static async Task<IResult> Logout(
        RefreshRequest request,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        await identity.LogoutAsync(request.RefreshToken, cancellationToken);

        return HttpResults.NoContent();
    }

    /// <summary>Maps a session or authentication failure to the mobile contract.</summary>
    private static IResult ToSessionResult(AuthSession? session)
    {
        if (session is null)
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.Unauthorized, "Unauthorized.");
        }

        var response = new AuthSessionResponse(
            session.AccessToken,
            session.RefreshToken,
            session.ExpiresInSeconds,
            session.ExpiresAtMillis);

        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(response));
    }
}
