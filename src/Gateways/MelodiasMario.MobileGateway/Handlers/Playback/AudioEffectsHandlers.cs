using System.Text.Json;
using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Requests.Playback;
using MelodiasMario.MobileGateway.Services.Playback;
using MelodiasMario.Playback.Contracts.BotCommands.Payloads;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Playback;

public static class AudioEffectsHandlers
{
    public static async Task<IResult> GetAsync(
        HttpContext httpContext,
        PlaybackOwnerClient playback,
        IdentityClient identity,
        CancellationToken ct,
        int page = 1)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        var state = await playback.EffectsAsync(guildId, ct);
        var presets = await playback.PresetsAsync(guildId, page, ct);
        var guild = await identity.GetGuildForUserAsync(userId, guildId, ct);
        var canManage = guild is not null
            && (guild.IsOwner || (guild.Permissions & (8UL | 32UL)) != 0);
        JsonElement? filters = state.Filters is null ? null : JsonSerializer.Deserialize<JsonElement>(state.Filters);
        return HttpResults.Ok(new
        {
            Filters = filters,
            Presets = presets.Names,
            CanManagePresets = canManage,
            presets.Page,
            presets.Pages
        });
    }

    public static async Task<IResult> ApplyAsync(
        HttpContext httpContext,
        AudioEffectsCommandPayload request,
        MobileCommandClient commands,
        IdentityClient identity,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        if (!request.IsWellFormed()
            || request.Commands.Any(IsPresetSaveCommand))
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = "InvalidAudioEffectsRequest"
            });
        }

        var command = await commands.EnqueueAsync(
            guildId, userId, BotControlCommandTypes.AudioEffects, JsonSerializer.Serialize(request), ct);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    public static async Task<IResult> SavePresetAsync(
        HttpContext httpContext,
        SaveAudioEffectPresetRequest request,
        MobileCommandClient commands,
        IdentityClient identity,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        if (request.Name is not { Length: >= 1 and <= 32 }
            || request.Name.Any(character => !char.IsAsciiLetterOrDigit(character)
                && character is not '_' and not '-')
            || request.Commands is not { Length: <= 39 }
            || request.Commands.Any(command => !IsDraftSettingCommand(command)))
        {
            return HttpResults.BadRequest(new
            {
                ErrorCode = "InvalidAudioEffectPresetRequest"
            });
        }

        var saveCommand = $"custom save {request.Name}" + (request.Overwrite ? " overwrite" : "");
        var payload = new AudioEffectsCommandPayload([.. request.Commands, saveCommand]);
        var command = await commands.EnqueueAsync(
            guildId, userId, BotControlCommandTypes.AudioEffects, JsonSerializer.Serialize(payload), ct);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    private static bool IsPresetSaveCommand(string command)
    {
        var arguments = command.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        return arguments.Length >= 2
            && arguments[0].Equals("custom", StringComparison.OrdinalIgnoreCase)
            && arguments[1].Equals("save", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDraftSettingCommand(string command)
    {
        if (string.IsNullOrWhiteSpace(command)
            || command.Length > 256
            || command.Any(char.IsControl))
        {
            return false;
        }

        var arguments = command.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        return arguments.Length > 0
               && arguments[0] is "speed" or "pitch" or "advanced";
    }
}
