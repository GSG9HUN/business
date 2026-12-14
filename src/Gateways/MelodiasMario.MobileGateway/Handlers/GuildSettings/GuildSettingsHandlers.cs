using System.Text.Json;
using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.GuildSettings;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.GuildSettings;

public static class GuildSettingsHandlers
{
    public static async Task<IResult> GetAsync(
        HttpContext context,
        IdentityClient identity,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, identity, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = "no-store";

        try
        {
            var snapshot = await playback.GetGuildSettingsAsync(guildId, userId, cancellationToken);
            return HttpResults.Ok(new GuildSettingsContract(snapshot.Access.Name, snapshot.Access.CanManage,
                snapshot.Access.Roles.Select(role => new GuildRoleContract(role.Id, role.Name)).ToArray(),
                snapshot.Persistent, snapshot.Autoplay, snapshot.Controls.VoteSkipEnabled, snapshot.Controls.DjRoleId?.ToString()));
        }
        catch (HttpRequestException exception)
        {
            return DiscordFailure(exception);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HttpResults.Json(new
            {
                ErrorCode = "GuildSettingsUnavailable"
            },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    public static async Task<IResult> UpdateAsync(
        HttpContext context,
        GuildSettingsChange request,
        IdentityClient identity,
        MobileCommandClient commands,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, identity, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        if (!request.IsWellFormed())
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = "InvalidGuildSettings"
            });
        }

        try
        {
            var access = await playback.GetGuildSettingsAccessAsync(guildId, userId, cancellationToken);

            var errorCode = access.Validate(request);
            if (errorCode is not null)
            {
                return errorCode == "ManageGuildRequired" ? HttpResults.Forbid() : HttpResults.BadRequest(new
                {
                    ErrorCode = errorCode
                });
            }

            var command = await commands.EnqueueAsync(guildId, userId,
                BotControlCommandTypes.GuildSettings, JsonSerializer.Serialize(request), cancellationToken);
            return BotControlCommandHttpMapper.ToAccepted(command);
        }
        catch (HttpRequestException exception)
        {
            return DiscordFailure(exception);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HttpResults.Json(new
            {
                ErrorCode = "GuildSettingsUnavailable"
            },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static IResult DiscordFailure(HttpRequestException exception)
    {
        return exception.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.NotFound
            ? HttpResults.StatusCode(StatusCodes.Status403Forbidden)
            : HttpResults.Json(new
            {
                ErrorCode = "GuildSettingsUnavailable"
            }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
