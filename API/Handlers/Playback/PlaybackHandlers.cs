using System.Text.Json;
using API.Mapping;
using API.Requests.Playback;
using DC_bot.BotControl;
using DC_bot.BotControl.Payloads;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Playback.UseCases;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.Playback;

/// <summary>
/// Accepts authorized playback commands and persists explicit repeat-mode changes.
/// </summary>
public static class PlaybackHandlers
{

    /// <summary>Authorizes and accepts an absolute output-volume change for the guild.</summary>
    /// <param name="httpContext">Authenticated context containing the validated guild identifier.</param>
    /// <param name="request">Volume percentage in the inclusive range 0-200.</param>
    /// <param name="repository">Durable command storage.</param>
    /// <param name="userRepository">Guild membership and premium authorization boundary.</param>
    /// <param name="ct">Cancels authorization and persistence.</param>
    /// <returns>An accepted command, access denial, or validation error.</returns>
    public static async Task<IResult> SetVolumeAsync(
        HttpContext httpContext,
        SetVolumeRequest request,
        IBotControlCommandsRepository repository,
        IMobileAppUserRepository userRepository,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        if (request.VolumePercent is < 0 or > 200)
        {
            return HttpResults.BadRequest(new { ErrorCode = "InvalidVolumeRequest" });
        }

        var payload = new SetVolumeCommandPayload(request.VolumePercent);
        var command = await repository.EnqueueAsync(
            guildId, userId, BotControlCommandTypes.SetVolume, JsonSerializer.Serialize(payload), ct);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>Validates and accepts a seek tied to the playback attempt observed by the authenticated caller.</summary>
    /// <param name="httpContext">The authenticated guild request context.</param>
    /// <param name="request">Absolute position and expected playback attempt.</param>
    /// <param name="repository">The durable command store.</param>
    /// <param name="userRepository">The guild membership and premium boundary.</param>
    /// <param name="ct">Cancels authorization and persistence.</param>
    /// <returns>Accepted command identity, access denial, or validation failure.</returns>
    public static async Task<IResult> SeekAsync(
        HttpContext httpContext,
        SeekPlaybackRequest request,
        IBotControlCommandsRepository repository,
        IMobileAppUserRepository userRepository,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        if (request.PositionSeconds < 0
            || request.ExpectedPlaybackOperationId == Guid.Empty)
        {
            return HttpResults.BadRequest(new { ErrorCode = "InvalidSeekRequest" });
        }

        var payload = new SeekPlaybackCommandPayload(request.PositionSeconds, request.ExpectedPlaybackOperationId);
        var command = await repository.EnqueueAsync(guildId, userId, BotControlCommandTypes.Seek, JsonSerializer.Serialize(payload), ct);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>
    /// Persists an authorized playback command for asynchronous execution by the bot.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="repository">The injected persistence contract used by this operation.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="ct">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> ExecuteAsync(
        HttpContext httpContext,
        IBotControlCommandsRepository repository,
        IMobileAppUserRepository userRepository,
        CancellationToken ct)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var commandName = (string)httpContext.Items["commandName"]!;
        var(userId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, guildId, ct);

        if (accessError is not null)
        {
            return accessError;
        }

        var command = await repository.EnqueueAsync(guildId, userId, commandName, ct);
        return BotControlCommandHttpMapper.ToAccepted(command);
    }

    /// <summary>
    /// Validates the requested repeat mode and persists repeat flags and the repeat-list snapshot.
    /// </summary>
    /// <param name="httpContext">The current HTTP request, authenticated principal, and validated route values.</param>
    /// <param name="request">The client request to validate and process.</param>
    /// <param name="userRepository">The injected persistence contract used by this operation.</param>
    /// <param name="setRepeatModeUseCase">Applies the requested mode in Playback.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The HTTP response, asynchronously when persistence or network access is required.</returns>
    public static async Task<IResult> SetRepeatModeAsync(
        HttpContext httpContext,
        SetRepeatModeRequest request,
        IMobileAppUserRepository userRepository,
        SetRepeatModeUseCase setRepeatModeUseCase,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var(_, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, userRepository, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var result = await setRepeatModeUseCase.ExecuteAsync(guildId, request.Mode, cancellationToken);
        if (result == RepeatChangeResult.Invalid)
        {
            return HttpResults.BadRequest(new { ErrorMessage = "Repeat mode must be one of: none, one, all." });
        }

        return HttpResults.NoContent();
    }
}
