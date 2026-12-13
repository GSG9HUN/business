using System.Text.Json;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using MelodiasMario.Playback.Core.BotCommands.UseCases;
using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Host.BotCommands;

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
        var (head, events) = await OutboxRepository.ReadAsync(db, guildId, after, cancellationToken);
        return new PlaybackEventPage(guildId, head, events.Select(item => new PlaybackEventEnvelope(
            item.EventId, item.Version, item.Channel, item.EventName,
            item.CommandJson is null ? null : Map(JsonSerializer.Deserialize<BotControlCommandRecord>(item.CommandJson)
                ?? throw new InvalidDataException("Missing command state.")))).ToArray());
    }

    private static BotCommandContract Map(BotControlCommandRecord item) =>
        new(item.CommandId, item.GuildId, item.UserId, item.Type, item.State.ToString(),
            item.ErrorMessage, item.CreatedAtUtc, item.ClaimedAtUtc, item.CompletedAtUtc, item.ResultJson);
}
