using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Messaging;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.BotCommands;

/// <summary>
/// Reads and mutates bot control commands state using short-lived contexts from the injected EF factory.
/// </summary>
/// <param name = "dbContextFactory">The injected factory used to create a fresh context for each operation or transaction attempt.</param>
public class BotControlCommandsRepository<TContext>(IDbContextFactory<TContext> dbContextFactory) : IBotControlCommandsRepository where TContext : DbContext
{
    private const string WorkerWakeUpChannel = "bot_control_commands";

    private static readonly Expression<Func<BotControlCommandEntity, BotControlCommandRecord>> Projection = entity =>
        new BotControlCommandRecord(
            entity.CommandId,
            entity.GuildId,
            entity.UserId,
            entity.Type,
            entity.Status,
            entity.PayloadJson,
            entity.ErrorMessage,
            entity.CreatedAtUtc,
            entity.ClaimedAtUtc,
            entity.CompletedAtUtc,
            entity.ResultJson
        )
        {
            OriginOperationId = entity.OriginOperationId,
            PlaylistSavedCount = entity.PlaylistSavedCount
        };

    private static readonly Func<BotControlCommandEntity, BotControlCommandRecord> MapToRecord = Projection.Compile();

    /// <inheritdoc/>
    public async Task<BotControlCommandRecord?> GetByCommandIdAsync(string commandId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(commandId))
        {
            return null;
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Set<BotControlCommandEntity>()
            .AsNoTracking()
            .Where(command => command.CommandId == commandId)
            .Select(Projection)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<BotControlCommandRecord> EnqueueAsync(ulong guildId, ulong userId, string type, CancellationToken cancellationToken)
    {
        return await EnqueueAsync(guildId, userId, type, null, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<BotControlCommandRecord> EnqueueAsync(ulong guildId, ulong userId, string type, string? payloadJson, CancellationToken cancellationToken) =>
        await InsertAsync(guildId, userId, type, payloadJson, null, cancellationToken);

    public Task<BotControlCommandRecord> EnqueueOnceAsync(ulong guildId, ulong userId, string type, string? payloadJson, string key, CancellationToken cancellationToken) =>
        InsertAsync(guildId, userId, type, payloadJson, key, cancellationToken);

    /// <summary>Persists the initial origin. Retries reuse the first row without rebinding its owner.</summary>
    private async Task<BotControlCommandRecord> InsertAsync(
        ulong guildId,
        ulong userId,
        string type,
        string? payloadJson,
        string? key,
        CancellationToken cancellationToken
    )
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var id = Guid.NewGuid();

            if (key is not null)
            {
                var scope = FormattableString.Invariant($"mobile-gateway:{guildId}:{userId}:{type.Length}:{type}:{key}");
                var hash = SHA256.HashData(Encoding.UTF8.GetBytes(scope));

                id = new Guid(hash.AsSpan(0, 16));
                // Serialize concurrent first attempts before checking the primary key at READ COMMITTED.

                var lockKey = BitConverter.ToInt64(hash);
                await dbContext.CurrentRole().Select(role => Pg.TransactionLock(lockKey) != null)
                    .SingleAsync(cancellationToken);
                var existing = await dbContext.Set<BotControlCommandEntity>().FindAsync([id.ToString()], cancellationToken);

                if (existing is not null)
                {
                    if (existing.UserId != userId || existing.GuildId != guildId || existing.Type != type || !SamePayload(existing.PayloadJson, payloadJson))
                    {
                        throw new CommandKeyConflictException();
                    }

                    await transaction.CommitAsync(cancellationToken);
                    return MapToRecord(existing);
                }
            }

            var botCommand = new BotControlCommandEntity
            {
                CommandId = id.ToString(),
                OriginOperationId = CommandEventScope.OriginFor(guildId),
                GuildId = guildId,
                Type = type,
                PayloadJson = payloadJson,
                UserId = userId,
                Status = BotControlCommandState.Pending,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            dbContext.Set<BotControlCommandEntity>().Add(botCommand);

            await dbContext.SaveChangesAsync(cancellationToken);
            await NotifyWorkerAsync(dbContext, cancellationToken);
            await NotifyCommandUpdatedAsync(dbContext, botCommand, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return MapToRecord(botCommand);
        }
        catch (Exception operationException)
        {
            await TransactionCleanup.TryRollbackAsync(transaction, operationException);
            throw;
        }
    }

    /// <inheritdoc/>
    public Task<BotControlCommandRecord?> ClaimNextPendingAsync(CancellationToken cancellationToken)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(dbContextFactory, ClaimNextPendingAsync, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<BotControlCommandRecord>> GetStartedAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.Set<BotControlCommandEntity>()
            .AsNoTracking()
            .Where(command => command.Status == BotControlCommandState.Started)
            .OrderBy(command => command.ClaimedAtUtc ?? command.CreatedAtUtc)
            .Select(Projection)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task MarkDoneAsync(string commandId, string? resultJson, CancellationToken cancellationToken)
    {
        await UpdateStatusAsync(commandId, BotControlCommandState.Done, null, resultJson, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task MarkFailedAsync(string commandId, string errorMessage, string? resultJson, CancellationToken cancellationToken)
    {
        await UpdateStatusAsync(commandId, BotControlCommandState.Failed, errorMessage, resultJson, cancellationToken);
    }

    /// <summary>
    /// Atomically claims the oldest eligible pending command so competing workers cannot execute the same claim.
    /// </summary>
    /// <param name = "dbContext">The caller&apos;s EF context, whose current transaction remains owned by the caller.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>The matching value, or null when no value satisfies the documented lookup.</returns>
    private static async Task<BotControlCommandRecord?> ClaimNextPendingAsync(TContext dbContext, CancellationToken cancellationToken)
    {
        var command = await dbContext.Set<BotControlCommandEntity>().Where(x => x.Status == BotControlCommandState.Pending)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.CommandId)
            .FirstOrDefaultAsync(cancellationToken);

        if (command is null)
        {
            return null;
        }

        command.Status = BotControlCommandState.Started;
        command.ClaimedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        await NotifyCommandUpdatedAsync(dbContext, command, cancellationToken);

        return MapToRecord(command);
    }

    /// <summary>
    /// Updates one command&apos;s durable terminal state and notification payload inside a transaction.
    /// </summary>
    /// <param name = "commandId">The command id value used by this storage contract.</param>
    /// <param name = "status">The status value used by this storage contract.</param>
    /// <param name = "errorMessage">The error message value used by this storage contract.</param>
    /// <param name = "resultJson">The result json value used by this storage contract.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    private async Task UpdateStatusAsync(string commandId, BotControlCommandState status, string? errorMessage, string? resultJson, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var commands = db.Set<BotControlCommandEntity>()
                .Where(command => command.CommandId == commandId);
            var completedAt = DateTimeOffset.UtcNow;
            var changed = await commands.Where(command => command.Status == BotControlCommandState.Started)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(command => command.Status, status)
                        .SetProperty(command => command.ErrorMessage, errorMessage)
                        .SetProperty(command => command.ResultJson, resultJson)
                        .SetProperty(command => command.CompletedAtUtc, completedAt),
                    cancellationToken
                );

            if (changed != 1)
            {
                throw new InvalidOperationException("Only a claimed command can be completed.");
            }

            var command = await commands.AsNoTracking()
                .SingleAsync(cancellationToken);
            await NotifyCommandUpdatedAsync(db, command, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception operationException)
        {
            await TransactionCleanup.TryRollbackAsync(transaction, operationException);
            throw;
        }
    }

    /// <summary>
    /// Issues the PostgreSQL notification that wakes the durable command worker after commit.
    /// </summary>
    /// <remarks>The notification is part of the current PostgreSQL transaction and becomes observable on commit. This method does not commit the caller&apos;s transaction.</remarks>
    /// <param name = "dbContext">The caller&apos;s EF context, whose current transaction remains owned by the caller.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    private static Task NotifyWorkerAsync(TContext dbContext, CancellationToken cancellationToken)
    {
        return dbContext.Database.IsRelational()
            ? dbContext.CurrentRole().Select(role => Pg.Notify(WorkerWakeUpChannel, string.Empty) != null)
                .SingleAsync(cancellationToken)
            : Task.CompletedTask;
    }

    private static Task NotifyCommandUpdatedAsync(TContext dbContext, BotControlCommandEntity command, CancellationToken cancellationToken) =>
        OutboxRepository.AppendCommandAsync(dbContext, MapToRecord(command), cancellationToken);

    private static bool SamePayload(string? left, string? right)
    {
        if (left == right)
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        try
        {
            using var first = JsonDocument.Parse(left);
            using var second = JsonDocument.Parse(right);

            return JsonElement.DeepEquals(first.RootElement, second.RootElement);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
