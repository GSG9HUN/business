using HttpResults = Microsoft.AspNetCore.Http.Results;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Core.GuildSettings.Models;
using MelodiasMario.MobileGateway.Core.GuildSettings;
using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.GuildSettings;

namespace MelodiasMario.MobileGateway.Handlers.GuildSettings;

/// <summary>Maps authenticated mobile music settings requests to Playback reads and commands.</summary>
public static class GuildSettingsHandlers
{
    private const string UnavailableCode = "GuildSettingsUnavailable";

    public static async Task<IResult> GetAsync(
        HttpContext context,
        IdentityClient identity,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items[GatewayRequestKeys.GuildId]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, identity, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;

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
                ErrorCode = UnavailableCode
            },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    /// <summary>Maps a settings edit to an accepted command, access denial or validation error.</summary>
    public static async Task<IResult> UpdateAsync(
        HttpContext context,
        GuildSettingsChange request,
        IdentityClient identity,
        UpdateGuildSettings updateGuildSettings,
        CancellationToken cancellationToken
    )
    {
        var guildId = (ulong)context.Items[GatewayRequestKeys.GuildId]!;
        var (userId, error) = await ApiUserContext.RequireGuildAccessAsync(context, identity, guildId, cancellationToken);

        if (error is not null)
        {
            return error;
        }

        try
        {
            var (command, errorCode) = await updateGuildSettings.ExecuteAsync(guildId, userId, request.ToEdit(), cancellationToken);

            return errorCode switch
            {
                null => BotControlCommandHttpMapper.ToAccepted(command!),
                GuildSettingsEdit.ManagementRequired => HttpResults.Forbid(),
                _ => HttpResults.BadRequest(new { ErrorCode = errorCode })
            };
        }
        catch (HttpRequestException exception)
        {
            return DiscordFailure(exception);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HttpResults.Json(new
            {
                ErrorCode = UnavailableCode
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
                ErrorCode = UnavailableCode
            }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
