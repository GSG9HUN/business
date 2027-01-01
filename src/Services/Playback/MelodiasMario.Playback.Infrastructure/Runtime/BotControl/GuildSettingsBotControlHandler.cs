using System.Text.Json;
using DSharpPlus;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.BotCommands.Models;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.PersistentVoice;

namespace MelodiasMario.Playback.Host.Runtime.BotControl;

/// <summary>Rechecks live guild permissions and applies one durable mobile preference through owned music services.</summary>
public sealed class GuildSettingsBotControlHandler(
    DiscordClient discordClient,
    UpdateGuildSettingsUseCase updateGuildSettingsUseCase,
    TwentyFourSevenService twentyFourSevenService,
    IRecommendationService recommendationService,
    IBotControlResultFactory resultFactory)
{
    /// <summary>Executes an absolute setting update; voice is required only when enabling persistent presence.</summary>
    public async Task<BotControlCommandResult> HandleAsync(
        BotControlCommandRecord command,
        CancellationToken cancellationToken)
    {
        GuildSettingsChange? payload;

        try
        {
            payload = JsonSerializer.Deserialize<GuildSettingsChange>(command.PayloadJson ?? "");
        }
        catch (JsonException)
        {
            return Fail(command, "InvalidGuildSettings");
        }

        if (payload is null || !payload.IsWellFormed())
        {
            return Fail(command, "InvalidGuildSettings");
        }

        var error = await updateGuildSettingsUseCase.ExecuteAsync(command.GuildId, command.UserId, payload,
            (enabled, token) => SetPersistentAsync(command, enabled, token), recommendationService.ManualRequest, cancellationToken);
        return error is null ? Success(command) : Fail(command, error);
    }

    private async Task<string?> SetPersistentAsync(BotControlCommandRecord command, bool enabled, CancellationToken cancellationToken)
    {
        if (!enabled)
        {
            await twentyFourSevenService.DisableAsync(command.GuildId, cancellationToken);
            return null;
        }

        var guild = await BotControlDiscordChannelResolver.TryGetGuildAsync(discordClient, command.GuildId, cancellationToken);
        if (guild is null)
        {
            return "GuildUnavailable";
        }

        var member = await guild.GetMemberAsync(command.UserId).WaitAsync(cancellationToken);
        var voice = member.VoiceState is null ? null : await member.VoiceState.GetChannelAsync().AsTask().WaitAsync(cancellationToken);
        if (voice is null || voice.GuildId != command.GuildId || !BotControlDiscordChannelResolver.IsVoiceCapableChannel(voice))
        {
            return "VoiceChannelRequired";
        }

        var preferences = await twentyFourSevenService.GetAsync(command.GuildId, cancellationToken);
        var preferred = preferences?.TextChannelId is { } id ? guild.Channels.GetValueOrDefault(id) : null;
        var text = preferred is not null && preferred.GuildId == guild.Id
            && BotControlDiscordChannelResolver.IsMessageCapableChannel(preferred) ? preferred : voice;
        var message = new BotControlDiscordMessage(new DiscordChannelWrapper(text, guild: guild), new DiscordUserWrapper(member));
        var saved = await twentyFourSevenService.SetAsync(message, true, new DiscordChannelWrapper(voice, guild: guild), cancellationToken);
        return saved is null ? "PersistentVoiceFailed" : null;
    }

    private BotControlCommandResult Success(BotControlCommandRecord command)
    {
        return resultFactory.Success(command, "Guild music settings saved.", shouldNotifyDiscord: false);
    }

    /// <summary>Builds a terminal rejection without sending an unsolicited Discord message.</summary>
    private BotControlCommandResult Fail(BotControlCommandRecord command, string errorCode)
    {
        return resultFactory.Failure(command, "Guild music settings could not be saved.", errorCode, shouldNotifyDiscord: false);
    }
}
