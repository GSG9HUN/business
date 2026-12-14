using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Services.Playback;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.BotControl;

public static class BotControlCommandHandler
{
    public static async Task<IResult> GetStatusAsync(
        string commandId,
        HttpContext httpContext,
        MobileCommandClient commands,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(commandId))
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Invalid command id."
            });
        }

        var command = await commands.GetByCommandIdAsync(commandId.Trim(), cancellationToken);

        if (command is null)
        {
            return HttpResults.NotFound(new
            {
                ErrorMessage = "Command was not found."
            });
        }

        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, command.GuildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        return command.UserId == discordUserId ? HttpResults.Ok(BotControlCommandHttpMapper.ToStatusResponse(command)) : HttpResults.Forbid();
    }
}
