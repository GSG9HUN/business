using Lavalink4NET.Players;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands.Models;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Common.Commands;

/// <summary>
/// Checks voice membership and Lavalink connection readiness before music operations are accepted.
/// </summary>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="remoteProbe">The remote probe supplied for this operation.</param>
/// <param name="isTestMod">The is test mod supplied for this operation.</param>
public class ValidationService(
    ILogger<ValidationService> logger,
    PlaybackRemoteProbe remoteProbe,
    bool isTestMod = false) : IValidationService, IUserValidationService
{

    /// <summary>
    /// Checks that the requesting Discord user may perform voice-bound music operations.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<UserValidationResult> ValidateUserAsync(IDiscordMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (IsBotUser(message))
        {
            logger.ValidationUserIsBot();
            return new UserValidationResult(false, string.Empty);
        }

        var (member, channel) = await DiscordVoiceContextProvider.GetMemberVoiceAsync(message, cancellationToken);
        if (channel is null)
        {
            logger.ValidationUserNotInVoiceChannel();
            return new UserValidationResult(false, ValidationErrorKeys.UserNotInVoiceChannel, member);
        }

        return new UserValidationResult(true, string.Empty, member);
    }

    /// <summary>
    /// Checks whether an event user is the currently authenticated bot.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <returns>Whether the requested check or operation succeeded.</returns>
    public bool IsBotUser(IDiscordMessage message)
    {
        return message.Author.IsBot && !isTestMod;
    }

    /// <summary>
    /// Validates Lavalink readiness using available player and remote voice-state evidence.
    /// </summary>
    /// <param name="connection">The lavalink player dependency used by this boundary.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<ConnectionValidationResult> ValidateConnectionAsync(
        ILavalinkPlayer connection,
        CancellationToken cancellationToken = default)
    {
        var valid = await LavalinkPlaybackAdapter.IsVoiceConnectedAsync(connection, remoteProbe, logger, cancellationToken);
        return valid
            ? new ConnectionValidationResult(true, string.Empty, connection)
            : new ConnectionValidationResult(false, ValidationErrorKeys.BotIsNotConnectedError, null);
    }
}
