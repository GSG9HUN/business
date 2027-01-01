using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.BotCommands.UseCases;

namespace MelodiasMario.Playback.Host.BotCommands;

/// <summary>Maps durable command results and outbox changes to the internal playback contract.</summary>
internal sealed class PlaybackCommandBridge(
    SubmitBotCommandUseCase submit,
    GetBotCommandStatusUseCase status,
    IPlaybackEventReader eventReader
) : IPlaybackCommandBridge
{
    /// <inheritdoc />
    public async Task<BotCommandContract> SubmitAsync(SubmitBotCommand request, CancellationToken cancellationToken)
    {
        var command = await submit.ExecuteAsync(
            request.GuildId,
            request.UserId,
            request.Type,
            request.PayloadJson,
            request.Key,
            cancellationToken
        );

        return Map(command);
    }

    /// <inheritdoc />
    public async Task<BotCommandContract?> StatusAsync(string commandId, ulong userId, CancellationToken cancellationToken)
    {
        var result = await status.ExecuteAsync(commandId, userId, cancellationToken);
        return result is null ? null : Map(result);
    }

    /// <inheritdoc />
    public async Task<PlaybackEventPage> PollAsync(ulong guildId, long? after, CancellationToken cancellationToken)
    {
        var page = await eventReader.ReadAsync(guildId, after, cancellationToken);
        var events = page.Events.Select(MapEvent)
            .ToArray();

        return new PlaybackEventPage(
            GuildId: guildId,
            Head: page.Head,
            Events: events,
            PlaybackVersion: page.PlaybackVersion,
            QueueVersion: page.QueueVersion
        );
    }

    /// <summary>Preserves the origin separately from private command lifecycle data.</summary>
    private static PlaybackEventEnvelope MapEvent(CommittedPlaybackEvent entry)
    {
        return new PlaybackEventEnvelope(
            EventId: entry.EventId,
            Version: entry.Version,
            Channel: entry.Channel,
            EventName: entry.EventName,
            Command: entry.Command is null ? null : Map(entry.Command),
            PayloadJson: entry.PayloadJson,
            StreamVersion: entry.StreamVersion,
            OriginOperationId: entry.OriginOperationId
        );
    }

    /// <summary>Excludes the submitted payload and idempotency key from the response.</summary>
    private static BotCommandContract Map(BotControlCommandRecord item) =>
        new(
            item.CommandId,
            item.GuildId,
            item.UserId,
            item.Type,
            item.State.ToString(),
            item.ErrorMessage,
            item.CreatedAtUtc,
            item.ClaimedAtUtc,
            item.CompletedAtUtc,
            item.ResultJson
        );
}
