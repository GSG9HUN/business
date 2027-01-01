using System.Text.Json;
using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Errors;
using MelodiasMario.MobileGateway.Public.Mapping;
using MelodiasMario.MobileGateway.Public.Requests.Playback;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.BotCommands.Payloads;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Playback;

/// <summary>Maps authorized mobile playback requests to commands and confirmed reads.</summary>
public static class PlaybackHandlers
{
    private const int MinimumPositionSeconds = 0;
    private const string InvalidVolumeCode = "InvalidVolumeRequest";
    private const string InvalidSeekCode = "InvalidSeekRequest";

    /// <summary>Reads only confirmed volume during command recovery or a manual volume refresh.</summary>
    public static async Task<IResult> GetVolumeAsync(
        HttpContext httpContext,
        PlaybackOwnerClient playback,
        IdentityClient identity,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, ct);
        if (accessError is not null)
        {
            return accessError;
        }

        var state = await playback.StateAsync(guildId, ct);
        return HttpResults.Ok(new
        {
            state.VolumePercent
        });
    }

    /// <summary>Validates the requested volume before sending the command.</summary>
    public static async Task<IResult> SetVolumeAsync(
        HttpContext httpContext,
        SetVolumeRequest request,
        MobileCommandClient commands,
        IdentityClient identity,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        if (request.VolumePercent is < AppConstants.MinimumVolumePercent or > AppConstants.MaximumVolumePercent)
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = InvalidVolumeCode
            });
        }

        var payload = new SetVolumeCommandPayload(request.VolumePercent);
        var command = await commands.EnqueueAsync(
            guildId, userId, BotControlCommandTypes.SetVolume, JsonSerializer.Serialize(payload), ct);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>Checks the expected playback operation and seek position.</summary>
    public static async Task<IResult> SeekAsync(
        HttpContext httpContext,
        SeekPlaybackRequest request,
        MobileCommandClient commands,
        IdentityClient identity,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        if (request.PositionSeconds < MinimumPositionSeconds
            || request.ExpectedPlaybackOperationId == Guid.Empty)
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = InvalidSeekCode
            });
        }

        var payload = new SeekPlaybackCommandPayload(request.PositionSeconds, request.ExpectedPlaybackOperationId);
        var command = await commands.EnqueueAsync(guildId, userId, BotControlCommandTypes.Seek, JsonSerializer.Serialize(payload), ct);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>Submits an authorized playback action for the guild.</summary>
    public static async Task<IResult> ExecuteAsync(
        HttpContext httpContext,
        MobileCommandClient commands,
        IdentityClient identity,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var commandName = (string)httpContext.Items["commandName"]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        var command = await commands.EnqueueAsync(guildId, userId, commandName, ct);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>Validates the repeat mode and translates the owner response.</summary>
    public static async Task<IResult> SetRepeatModeAsync(
        HttpContext httpContext,
        SetRepeatModeRequest request,
        IdentityClient identity,
        PlaybackOwnerClient playback,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items[GatewayRequestKeys.GuildId]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var result = await playback.SetRepeatAsync(guildId, userId, request.Mode, cancellationToken);
        if (result == RepeatChangeResult.Invalid)
        {
            return DomainToHttpMapper.ToHttpError(ApiErrorCode.InvalidInput, "Repeat mode must be one of: none, one, all.");
        }

        return HttpResults.NoContent();
    }
}
