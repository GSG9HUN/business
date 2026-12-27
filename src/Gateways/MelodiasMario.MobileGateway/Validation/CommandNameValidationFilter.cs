using MelodiasMario.MobileGateway.Public.Errors;
using static Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Validation;

/// <summary>
/// Validates and normalizes mobile playback command names.
/// </summary>
public class CommandNameValidationFilter : IEndpointFilter
{
    private const string RouteKey = "commandName";

    private static readonly string[] AllowedCommands =
    [
        BotControlCommandTypes.Join,
        BotControlCommandTypes.Pause,
        BotControlCommandTypes.Resume,
        BotControlCommandTypes.Skip,
        BotControlCommandTypes.Previous,
        BotControlCommandTypes.Leave,
        BotControlCommandTypes.Stop,
        BotControlCommandTypes.Repeat,
        BotControlCommandTypes.RepeatList
    ];

    private static readonly Dictionary<string, string> Commands =
        AllowedCommands.ToDictionary(
            name => name,
            name => name == BotControlCommandTypes.Stop
                ? BotControlCommandTypes.Leave
                : name,
            StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Resolves the canonical playback command before execution.
    /// </summary>
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;

        var name = http.Request.RouteValues[RouteKey]
            ?.ToString()
            ?.Trim();

        if (name is null || !Commands.TryGetValue(name, out var command))
        {
            return ValueTask.FromResult<object?>(BadRequest(new
            {
                Code = ApiErrorCode.Validation,
                Message = "Invalid playback command.",
                Errors = new Dictionary<string, string[]>
                {
                    [RouteKey] = [$"Allowed values: {string.Join(", ", AllowedCommands)}."]
                }
            }));
        }

        http.Items[RouteKey] = command;

        return next(context);
    }
}
