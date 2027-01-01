using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Errors;
using MelodiasMario.MobileGateway.Public.Mapping;
using MelodiasMario.MobileGateway.Services.Playback;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.BotControl;

/// <summary>Returns the status of mobile playback commands.</summary>
public static class BotControlCommandHandler
{
    /// <summary>Checks command ownership and returns the command status.</summary>
    public static async Task<IResult> GetStatusAsync(
        string commandId,
        HttpContext httpContext,
        MobileCommandClient commands,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(commandId))
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Invalid command id.");
        }

        var command = await commands.GetByCommandIdAsync(commandId.Trim(), cancellationToken);

        if (command is null)
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.NotFound, "Command was not found.");
        }

        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, command.GuildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        return command.UserId == discordUserId ? HttpResults.Ok(BotControlCommandHttpMapper.ToStatusResponse(command)) : HttpResults.Forbid();
    }
}
