using System.Data.Common;
using System.Diagnostics.Metrics;
using MelodiasMario.Playback.Core.Lifecycle;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>Counts EF round trips within reconciliation. PostgreSQL writes may also return rows.</summary>
public sealed class RecoveryDbMetrics : DbCommandInterceptor
{
    private const string SelectKeyword = "SELECT";
    private const string GuildTag = "guild.id";
    private const string OperationTag = "operation";
    private const string ReadOperation = "read";
    private const string WriteOperation = "write";
    private const string MeterName = "MelodiasMario.Playback.Recovery";
    private const string CommandCount = "playback.recovery.db.commands";
    private static readonly Meter Meter = new(MeterName);
    internal static readonly RecoveryDbMetrics Instance = new();
    private static readonly Counter<long> Commands = Meter.CreateCounter<long>(CommandCount);

    /// <summary>Associates database diagnostics with the current guild recovery pass.</summary>
    public static IDisposable ForGuild(ulong guild) => RecoveryMeasurementScope.ForGuild(guild);

    /// <summary>Classifies commands by source and SQL verb, independently of returned rows.</summary>
    private static void Count(DbCommand command, CommandEventData data)
    {
        if (RecoveryMeasurementScope.ActiveGuild is not { } guild || !Commands.Enabled)
        {
            return;
        }

        var read = data.CommandSource != CommandSource.SaveChanges
            && command.CommandText.AsSpan()
                .TrimStart()
                .StartsWith(SelectKeyword, StringComparison.OrdinalIgnoreCase);
        Commands.Add(
            1,
            new KeyValuePair<string, object?>(GuildTag, guild),
            new KeyValuePair<string, object?>(OperationTag, read ? ReadOperation : WriteOperation)
        );
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default
    )
    {
        Count(command, eventData);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        Count(command, eventData);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default
    )
    {
        Count(command, eventData);
        return ValueTask.FromResult(result);
    }
}
