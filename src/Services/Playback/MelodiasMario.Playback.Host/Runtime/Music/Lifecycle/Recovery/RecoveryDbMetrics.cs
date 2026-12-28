using System.Data.Common;
using System.Diagnostics.Metrics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>Counts EF round trips within reconciliation. PostgreSQL writes may also return rows.</summary>
internal sealed class RecoveryDbMetrics : DbCommandInterceptor
{
    internal static readonly RecoveryDbMetrics Instance = new();
    private static readonly AsyncLocal<Scope?> Current = new();
    private static readonly Meter Meter = new("MelodiasMario.Playback.Recovery");
    private static readonly Counter<long> Commands = Meter.CreateCounter<long>("playback.recovery.db.commands");

    private sealed class Scope(ulong guild, Scope? previous) : IDisposable
    {
        internal readonly string Guild = guild.ToString(System.Globalization.CultureInfo.InvariantCulture);
        internal volatile bool Closed;

        public void Dispose()
        {
            Closed = true;
            Current.Value = previous;
        }
    }

    internal static IDisposable ForGuild(ulong guild) => Current.Value = new Scope(guild, Current.Value);

    private static void Count(DbCommand command, CommandEventData data)
    {
        if (Current.Value is not { Closed: false } scope || !Commands.Enabled)
        {
            return;
        }

        var read = data.CommandSource != CommandSource.SaveChanges && command.CommandText.AsSpan().TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase);
        Commands.Add(1, new KeyValuePair<string, object?>("guild.id", scope.Guild), new KeyValuePair<string, object?>("operation", read ? "read" : "write"));
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Count(command, eventData);
        return ValueTask.FromResult(result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Count(command, eventData);
        return ValueTask.FromResult(result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Count(command, eventData);
        return ValueTask.FromResult(result);
    }
}
