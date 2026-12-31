using System.Text.Json;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.BotCommands.UseCases;
using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Host.BotCommands;

/// <summary>Maps durable command results and outbox changes to the internal playback contract.</summary>
internal sealed class PlaybackCommandBridge<TContext>(
    SubmitBotCommandUseCase submit,
    GetBotCommandStatusUseCase status,
    IDbContextFactory<TContext> factory) : IPlaybackCommandBridge where TContext : DbContext
{
    public async Task<BotCommandContract> SubmitAsync(SubmitBotCommand request, CancellationToken cancellationToken) =>
        Map(await submit.ExecuteAsync(request.GuildId, request.UserId, request.Type, request.PayloadJson, request.Key, cancellationToken));

    public async Task<BotCommandContract?> StatusAsync(string commandId, ulong userId, CancellationToken cancellationToken)
    {
        var result = await status.ExecuteAsync(commandId, userId, cancellationToken);
        return result is null ? null : Map(result);
    }

    public async Task<PlaybackEventPage> PollAsync(ulong guildId, long? after, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);

        var page = await OutboxRepository.ReadAsync(
            db,
            guildId,
            after,
            cancellationToken
        );

        return new PlaybackEventPage(
            GuildId: guildId,
            Head: page.Head,
            Events: page.Events.Select(MapEvent).ToArray(),
            PlaybackVersion: page.PlaybackVersion,
            QueueVersion: page.QueueVersion
        );
    }

    /// <summary>Preserves the origin separately from private command lifecycle data.</summary>
    private static PlaybackEventEnvelope MapEvent(OutboxEntry entry)
    {
        BotCommandContract? command = null;

        if (entry.CommandJson is not null)
        {
            var commandRecord =
                JsonSerializer.Deserialize<BotControlCommandRecord>(
                    entry.CommandJson
                ) ?? throw new InvalidDataException("Missing command state.");

            command = Map(commandRecord);
        }

        return new PlaybackEventEnvelope(
            EventId: entry.EventId,
            Version: entry.Version,
            Channel: entry.Channel,
            EventName: entry.EventName,
            Command: command,
            PayloadJson: entry.PayloadJson,
            StreamVersion: entry.StreamVersion,
            OriginOperationId: entry.OriginOperationId
        );
    }

    private static BotCommandContract Map(BotControlCommandRecord item) =>
        new(item.CommandId, item.GuildId, item.UserId, item.Type, item.State.ToString(),
            item.ErrorMessage, item.CreatedAtUtc, item.ClaimedAtUtc, item.CompletedAtUtc, item.ResultJson);
}
