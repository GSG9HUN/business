using System.Text.Json;
using DC_bot.BotControl.Payloads;
using DC_bot.Interface.Service.BotControl;
using DC_bot.Interface.Service.BotControl.Models;
using DC_bot.Interface.Service.Music.Discovery;
using DC_bot.Interface.Service.Persistence.Discovery;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using DC_bot.Service.Music.Controls;
using DC_bot.Service.Music.Lifecycle.PersistentVoice;
using DC_bot.Wrapper.Discord;
using DSharpPlus;
using DSharpPlus.Entities;

namespace DC_bot.Service.BotControl;

/// <summary>Rechecks live guild permissions and applies one durable mobile preference through owned music services.</summary>
public sealed class GuildSettingsBotControlHandler(
    DiscordClient discordClient,
    IGuildDataRepository guildRepository,
    IDiscoverySettingsRepository discoverySettingsRepository,
    MusicControlSettingsService musicControlSettingsService,
    TwentyFourSevenService twentyFourSevenService,
    IRecommendationService recommendationService,
    IBotControlResultFactory resultFactory)
{
    /// <summary>Executes an absolute setting update; voice is required only when enabling persistent presence.</summary>
    public async Task<BotControlCommandResult> HandleAsync(
        BotControlCommandRecord command,
        CancellationToken cancellationToken)
    {
        GuildSettingsCommandPayload? payload;

        try
        {
            payload = JsonSerializer.Deserialize<GuildSettingsCommandPayload>(command.PayloadJson ?? "");
        }
        catch (JsonException)
        {
            return Fail(command, "InvalidGuildSettings");
        }

        if (payload is null || !payload.IsWellFormed())
        {
            return Fail(command, "InvalidGuildSettings");
        }

        if (!await guildRepository.IsPremiumAsync(command.GuildId, cancellationToken))
        {
            return Fail(command, "PremiumRequired");
        }

        var guild = await BotControlDiscordChannelResolver.TryGetGuildAsync(discordClient, command.GuildId, cancellationToken);

        if (guild is null)
        {
            return Fail(command, "GuildUnavailable");
        }

        var member = await guild.GetMemberAsync(command.UserId).WaitAsync(cancellationToken);

        if (!member.Permissions.HasPermission(DiscordPermission.ManageGuild)
            && !member.Permissions.HasPermission(DiscordPermission.Administrator))
        {
            return Fail(command, "ManageGuildRequired");
        }

        if (payload.Setting == "autoplay")
        {
            await discoverySettingsRepository.SetAutoplayAsync(command.GuildId, payload.Enabled!.Value, cancellationToken);
            recommendationService.ManualRequest(command.GuildId);
            return Success(command);
        }

        var memberVoiceChannel = member.VoiceState is null
            ? null
            : await member.VoiceState.GetChannelAsync().AsTask().WaitAsync(cancellationToken);
        var channel = memberVoiceChannel
            ?? guild.Channels.Values.FirstOrDefault(BotControlDiscordChannelResolver.IsMessageCapableChannel);

        if (channel is null)
        {
            return Fail(command, "GuildChannelUnavailable");
        }

        var message = new BotControlDiscordMessage(
            new DiscordChannelWrapper(channel, guild: guild),
            new DiscordUserWrapper(member));

        if (payload.Setting == "persistent")
        {
            var voiceChannel = memberVoiceChannel;

            if (payload.Enabled == true && voiceChannel is null)
            {
                return Fail(command, "VoiceChannelRequired");
            }

            var saved = await twentyFourSevenService.SetAsync(
                message, payload.Enabled!.Value,
                voiceChannel is null ? null : new DiscordChannelWrapper(voiceChannel, guild: guild),
                cancellationToken);
            return saved is null ? Fail(command, "PersistentVoiceFailed") : Success(command);
        }

        var arguments = payload.Setting == "voteSkip"
            ? "vote-skip " + (payload.Enabled == true ? "on" : "off")
            : "dj-role " + (payload.RoleId ?? "clear");
        var result = await musicControlSettingsService.ConfigureAsync(message, arguments, cancellationToken);
        return result.Success ? Success(command) : Fail(command, result.ErrorCode ?? "GuildSettingsFailed");
    }

    /// <summary>Builds a terminal mobile-only success acknowledgement.</summary>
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
