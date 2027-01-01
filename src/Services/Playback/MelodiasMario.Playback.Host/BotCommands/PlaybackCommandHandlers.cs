using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Contracts.Owner.V1.Constants;
using MelodiasMario.Playback.Core.BotCommands;

namespace MelodiasMario.Playback.Host.BotCommands;

/// <summary>Handles playback command requests and maps responses to the HTTP contract.</summary>
internal static class PlaybackCommandHandlers
{
    private const int MaximumCommandTypeLength = 128;

    private const string KeyParameter = "key";

    /// <summary>Preserves the validated origin after checking the delegated actor.</summary>
    internal static async Task<IResult> SubmitAsync(
        SubmitBotCommand request,
        HttpContext http,
        ClaimsPrincipal user,
        IPlaybackCommandBridge bridge,
        CancellationToken cancellationToken
    )
    {
        if (!InternalAuthentication.HasDelegatedGuild(user, request.GuildId)
            || user.FindFirstValue(InternalTokenIssuer.ActorClaim) != request.UserId.ToString())
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (string.IsNullOrWhiteSpace(request.Type)
            || request.Type.Length > MaximumCommandTypeLength
            || request.Key is null)
        {
            return Results.BadRequest();
        }

        try
        {
            using var origin = new CommandEventScope(request.GuildId, OperationHeader.Read(http));
            var command = await bridge.SubmitAsync(request, cancellationToken);
            return Results.Accepted($"{PlaybackCommandRoutes.Root}{PlaybackCommandRoutes.Commands}/{command.CommandId}", command);
        }
        catch (CommandKeyConflictException)
        {
            return Results.Conflict();
        }
        catch (ArgumentException error) when (error.ParamName == KeyParameter)
        {
            return Results.BadRequest();
        }
    }

    /// <summary>Returns the status of a command owned by the caller.</summary>
    internal static async Task<IResult> StatusAsync(
        string id, ClaimsPrincipal user, IPlaybackCommandBridge bridge, CancellationToken cancellationToken)
    {
        if (!ulong.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var subject)
            || subject == AppConstants.InvalidId)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var command = await bridge.StatusAsync(id, subject, cancellationToken);
            return command is null ? Results.NotFound() : Results.Ok(command);
        }
        catch (CommandAccessDeniedException)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    /// <summary>Returns the next event page for the requested guild.</summary>
    internal static async Task<IResult> PollAsync(
        ulong guildId, long? after, ClaimsPrincipal user, IPlaybackCommandBridge bridge, CancellationToken cancellationToken)
    {
        // Only the gateway's service credential may consume the stream. Delegated tokens are not feed credentials.
        if (user.HasClaim(claim => claim.Type is JwtRegisteredClaimNames.Sub
            or InternalTokenIssuer.ActorClaim
            or InternalTokenIssuer.GuildClaim))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (guildId == AppConstants.InvalidId
            || after < AppConstants.MinimumEventCursor)
        {
            return Results.BadRequest();
        }

        return Results.Ok(await bridge.PollAsync(guildId, after, cancellationToken));
    }
}
