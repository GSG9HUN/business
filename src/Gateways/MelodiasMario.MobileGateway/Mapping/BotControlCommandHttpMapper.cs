using MelodiasMario.MobileGateway.Public.Responses.BotControl;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Mapping;

internal static class BotControlCommandHttpMapper
{
    internal static IResult ToAccepted(BotCommandContract command)
    {
        return HttpResults.Accepted($"/api/commands/{command.CommandId}", ToResponse(command));
    }

    internal static BotControlCommandStatusResponse ToStatusResponse(BotCommandContract command)
    {
        return new BotControlCommandStatusResponse(command.CommandId, command.GuildId.ToString(), command.Type, command.State.ToLowerInvariant(), command.ErrorMessage, command.ResultJson, command.CreatedAtUtc, command.ClaimedAtUtc, command.CompletedAtUtc);
    }

    private static BotControlCommandResponse ToResponse(BotCommandContract command)
    {
        return new BotControlCommandResponse(command.CommandId, command.Type, command.State.ToLowerInvariant());
    }

}
