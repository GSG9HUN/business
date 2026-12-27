using MelodiasMario.MobileGateway.Public.Errors;
using static Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Validation;

public class CommandNameValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var routeValues = context.HttpContext.Request.RouteValues;
        var commandName = routeValues["commandName"]?.ToString();

        if (!TryNormalize(commandName, out var normalizedCommand))
        {
            return BadRequest(new
            {
                Code = ApiErrorCode.Validation,
                Message = "Invalid playback command.",
                Errors = new Dictionary<string, string[]> { ["commandName"] = ["Allowed values: join, pause, resume, skip, previous, leave, stop, repeat, repeatList."] }
            });
        }

        context.HttpContext.Items["commandName"] = normalizedCommand;
        return await next(context);
    }

    private static bool TryNormalize(string? commandName, out string normalizedCommand)
    {
        normalizedCommand = commandName?.Trim()
            .ToLowerInvariant() switch
        {
            BotControlCommandTypes.Pause => BotControlCommandTypes.Pause,
            BotControlCommandTypes.Resume => BotControlCommandTypes.Resume,
            BotControlCommandTypes.Skip => BotControlCommandTypes.Skip,
            BotControlCommandTypes.Previous => BotControlCommandTypes.Previous,
            BotControlCommandTypes.Leave => BotControlCommandTypes.Leave,
            BotControlCommandTypes.Stop => BotControlCommandTypes.Leave,
            BotControlCommandTypes.Repeat => BotControlCommandTypes.Repeat,
            BotControlCommandTypes.Join => BotControlCommandTypes.Join,
            "repeatlist" => BotControlCommandTypes.RepeatList,
            _ => string.Empty
        };
        return normalizedCommand.Length > 0;
    }
}
