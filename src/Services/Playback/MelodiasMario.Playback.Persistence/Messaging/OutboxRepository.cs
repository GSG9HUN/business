using System.Data;
using System.Text.Json;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Messaging;

public static class OutboxRepository
{
    // One locked head per guild preserves commit order, even when writers commit out of order across guilds.
    private const int RetainedEvents = 1024;

    internal static async Task AppendAsync(
        DbContext db, ulong guildId, string channel, string eventName,
        BotControlCommandRecord? command, CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational())
        {
            return;
        }

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("A playback event must share the mutation transaction.");
        }

        var guild = (decimal)guildId;
        var json = command is null ? null : JsonSerializer.Serialize(command);
        var wake = $"{command?.CommandId ?? guildId.ToString()}|{eventName}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            WITH head AS (
                INSERT INTO playback_streams (guild_id, version) VALUES ({guild}, 1)
                ON CONFLICT (guild_id) DO UPDATE SET version = playback_streams.version + 1
                RETURNING guild_id, version
            ), prune AS (
                DELETE FROM playback_outbox o USING head h
                WHERE o.guild_id = h.guild_id AND o.version <= h.version - {RetainedEvents}
            )
            INSERT INTO playback_outbox (guild_id, version, event_id, channel, event_name, command_json)
            SELECT guild_id, version, {Guid.NewGuid()}, {channel}, {eventName}, {json} FROM head;
            SELECT pg_notify({channel}, {wake});
            """, cancellationToken);
    }

    public static async Task<(long Head, IReadOnlyList<OutboxEntry> Events)> ReadAsync(
        DbContext db, ulong guildId, long? after, CancellationToken cancellationToken)
    {
        var guild = (decimal)guildId;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var head = await db.Database.SqlQuery<long>($"""
            SELECT version AS "Value" FROM playback_streams WHERE guild_id = {guild}
            """).SingleOrDefaultAsync(cancellationToken);
        IReadOnlyList<OutboxEntry> events = [];
        if (after is long cursor && cursor < head)
        {
            events = await db.Database.SqlQuery<OutboxEntry>($"""
                SELECT version AS "Version", event_id AS "EventId", channel AS "Channel",
                       event_name AS "EventName", command_json AS "CommandJson"
                FROM playback_outbox WHERE guild_id = {guild} AND version > {cursor}
                ORDER BY version LIMIT 128
                """).ToListAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return (head, events);
    }
}
