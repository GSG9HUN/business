using System.Security.Claims;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Repositories.BotControl;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands.UseCases;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Host.BotCommands;

public static class PlaybackCommandEndpoints
{
    public static void Register(IServiceCollection services, IConfiguration configuration, bool authenticated)
    {
        if (!authenticated)
        {
            throw new InvalidOperationException("The command bridge requires internal authentication.");
        }

        var connection = configuration.GetConnectionString("Playback")
            ?? throw new InvalidOperationException("Missing Playback connection string.");
        services.AddDbContextFactory<PlaybackCommandDbContext>(options => options.UseNpgsql(connection));
        services.AddSingleton<IBotControlCommandsRepository, BotControlCommandsRepository<PlaybackCommandDbContext>>();
        services.AddScoped<SubmitBotCommandUseCase>();
        services.AddScoped<GetBotCommandStatusUseCase>();
        services.AddScoped<IPlaybackCommandBridge, PlaybackCommandBridge<PlaybackCommandDbContext>>();
    }

    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/internal/v1/playback")
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(context);
            });
        group.MapPost("/commands", SubmitAsync);
        group.MapGet("/commands/{id}", StatusAsync);
        group.MapGet("/events", PollAsync);
    }

    private static async Task<IResult> SubmitAsync(
        SubmitBotCommand request, ClaimsPrincipal user, IPlaybackCommandBridge bridge, CancellationToken cancellationToken)
    {
        if (!InternalAuthentication.HasDelegatedGuild(user, request.GuildId)
            || user.FindFirstValue("actor_id") != request.UserId.ToString())
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (string.IsNullOrWhiteSpace(request.Type) || request.Type.Length > 128 || request.Key is null)
        {
            return Results.BadRequest();
        }

        try
        {
            var command = await bridge.SubmitAsync(request, cancellationToken);
            return Results.Accepted($"/internal/v1/playback/commands/{command.CommandId}", command);
        }
        catch (CommandKeyConflictException)
        {
            return Results.Conflict();
        }
        catch (ArgumentException error) when (error.ParamName == "key")
        {
            return Results.BadRequest();
        }
    }

    private static async Task<IResult> StatusAsync(
        string id, ClaimsPrincipal user, IPlaybackCommandBridge bridge, CancellationToken cancellationToken)
    {
        if (!ulong.TryParse(user.FindFirstValue("sub"), out var subject) || subject == 0)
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

    private static async Task<IResult> PollAsync(
        ulong guildId, long? after, ClaimsPrincipal user, IPlaybackCommandBridge bridge, CancellationToken cancellationToken)
    {
        // Only the gateway's service credential may consume the stream. Delegated tokens are not feed credentials.
        if (user.HasClaim(claim => claim.Type is "sub" or "actor_id" or "guild_id"))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (guildId == 0 || after < 0)
        {
            return Results.BadRequest();
        }

        return Results.Ok(await bridge.PollAsync(guildId, after, cancellationToken));
    }
}
