using System.Text.Json;
using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Requests.Queue;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.BotCommands.Payloads;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Queue;

public static class QueueHandlers
{
    public static async Task<IResult> GetAsync(
        HttpContext httpContext,
        IdentityClient identity,
        QueueSnapshotService queueSnapshot,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        return HttpResults.Ok(await queueSnapshot.ReadAsync(guildId, cancellationToken));
    }

    public static async Task<IResult> EnqueueAsync(
        HttpContext httpContext,
        EnqueueRequest request,
        IdentityClient identity,
        MobileCommandClient commands,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (string.IsNullOrWhiteSpace(request.Query))
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Query is required."
            });
        }

        var user = await identity.GetCurrentUserAsync(discordUserId, cancellationToken);
        var requestedBy = string.IsNullOrWhiteSpace(user?.GlobalName) ? user?.Username : user.GlobalName;

        if (
            !TryParseOptionalChannelId(
            request.VoiceChannelId,
            out var voiceChannelId))
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "VoiceChannelId must be a valid Discord snowflake."
            });
        }

        if (
            !TryParseOptionalChannelId(
            request.TextChannelId,
            out var textChannelId))
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "TextChannelId must be a valid Discord snowflake."
            });
        }

        var payloadJson = JsonSerializer.Serialize(new QueueEnqueueCommandPayload(request.Query.Trim(), string.IsNullOrWhiteSpace(request.SearchMode) ? null : request.SearchMode.Trim(), requestedBy, voiceChannelId, textChannelId));
        var command = await commands.EnqueueAsync(guildId, discordUserId, BotControlCommandTypes.Play, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    public static async Task<IResult> ClearAsync(
        HttpContext httpContext,
        IdentityClient identity,
        MobileCommandClient commands,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var command = await commands.EnqueueAsync(guildId, discordUserId, BotControlCommandTypes.Clear, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    public static async Task<IResult> RemoveAsync(
        HttpContext httpContext,
        int trackNumber,
        IdentityClient identity,
        MobileCommandClient commands,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (trackNumber <= 0)
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Track number must be greater than zero."
            });
        }

        var payloadJson = JsonSerializer.Serialize(new QueueRemoveCommandPayload(trackNumber));
        var command = await commands.EnqueueAsync(guildId, discordUserId, BotControlCommandTypes.Remove, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    public static async Task<IResult> ShuffleAsync(
        HttpContext httpContext,
        IdentityClient identity,
        MobileCommandClient commands,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var command = await commands.EnqueueAsync(guildId, discordUserId, BotControlCommandTypes.Shuffle, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    public static async Task<IResult> MoveToIndexAsync(
        HttpContext httpContext,
        int trackIndex,
        int targetIndex,
        IdentityClient identity,
        MobileCommandClient commands,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        if (trackIndex < 0)
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Track index must be greater than or equal to zero."
            });
        }

        if (targetIndex < 0)
        {
            return HttpResults.BadRequest(new
            {
                ErrorMessage = "Target index must be greater than or equal to zero."
            });
        }

        var payloadJson = JsonSerializer.Serialize(new QueueMoveToIndexCommandPayload(trackIndex, targetIndex));
        var command = await commands.EnqueueAsync(guildId, discordUserId, BotControlCommandTypes.MoveToIndex, payloadJson, cancellationToken);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    private static bool TryParseOptionalChannelId(string? value, out ulong? channelId)
    {
        channelId = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (!ulong.TryParse(value.Trim(), out var parsedChannelId))
        {
            return false;
        }

        channelId = parsedChannelId;
        return true;
    }
}
