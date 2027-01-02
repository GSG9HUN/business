using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;

namespace MelodiasMario.PostgreSql;

/// <summary>Translates PostgreSQL catalog, locking and session functions in EF queries.</summary>
internal static class Pg
{
    private const string OperationSetting = "melodias.origin_operation_id";
    private const string RoleKeyword = "CURRENT_USER";

    /// <summary>Maps the login role view and SQL functions without adding objects to the deployment schema.</summary>
    internal static void ConfigurePostgreSql(this ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new RuntimeRoleConfiguration());

        foreach (var method in typeof(Pg).GetMethods(BindingFlags.NonPublic | BindingFlags.Static))
        {
            if (method.GetCustomAttribute<DbFunctionAttribute>() is { } function)
            {
                modelBuilder.HasDbFunction(method)
                    .HasName(function.Name!)
                    .IsBuiltIn();
            }
        }

        modelBuilder.HasDbFunction(() => CurrentRoleName())
            .HasTranslation(_ => new SqlFunctionExpression(RoleKeyword, nullable: false, typeof(string), typeMapping: null));
    }

    /// <summary>Provides exactly one row for scalar expressions, including when all application tables are empty.</summary>
    internal static IQueryable<RuntimeRole> CurrentRole(this DbContext db)
    {
        return db.Set<RuntimeRole>()
            .AsNoTracking()
            .Where(role => role.Name == CurrentRoleName());
    }

    /// <summary>Passes the caller's operation to triggers for the remaining lifetime of this transaction.</summary>
    internal static Task SetOriginAsync(this DbContext db, string operationId, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("The operation origin requires an active transaction.");
        }

        return db.CurrentRole().Select(role => SetLocal(OperationSetting, operationId, true))
            .SingleAsync(cancellationToken);
    }

    /// <summary>Maps the niladic current role keyword emitted without parentheses.</summary>
    private static string CurrentRoleName() => throw new NotSupportedException();

    /// <summary>Expands a parameterized set of unsigned Discord identifiers as PostgreSQL numeric values.</summary>
    [DbFunction("unnest", IsBuiltIn = true)]
    internal static decimal UserId(decimal[] ids) => throw new NotSupportedException();

    /// <summary>Expands signed advisory keys before locking them in a deterministic order.</summary>
    [DbFunction("unnest", IsBuiltIn = true)]
    internal static long LockKey(long[] keys) => throw new NotSupportedException();

    /// <summary>Returns the connected database name.</summary>
    [DbFunction("current_database", IsBuiltIn = true)]
    internal static string CurrentDatabase() => throw new NotSupportedException();

    /// <summary>Checks table privileges of the current role.</summary>
    [DbFunction("has_table_privilege", IsBuiltIn = true)]
    internal static bool HasTable(string table, string privilege) => throw new NotSupportedException();

    /// <summary>Checks column privileges including table-wide grants.</summary>
    [DbFunction("has_column_privilege", IsBuiltIn = true)]
    internal static bool HasColumn(string table, string column, string privilege) => throw new NotSupportedException();

    /// <summary>Checks access to the named schema.</summary>
    [DbFunction("has_schema_privilege", IsBuiltIn = true)]
    internal static bool HasSchema(string schema, string privilege) => throw new NotSupportedException();

    /// <summary>Checks database privileges.</summary>
    [DbFunction("has_database_privilege", IsBuiltIn = true)]
    internal static bool HasDatabase(string database, string privilege) => throw new NotSupportedException();

    /// <summary>Checks access to the named sequence.</summary>
    [DbFunction("has_sequence_privilege", IsBuiltIn = true)]
    internal static bool HasSequence(string sequence, string privilege) => throw new NotSupportedException();

    /// <summary>Resolves the catalog identifier of a table or view.</summary>
    [DbFunction("to_regclass", IsBuiltIn = true)]
    internal static uint? RelationId(string name) => throw new NotSupportedException();

    /// <summary>Sets a transaction-local value for database triggers.</summary>
    [DbFunction("set_config", IsBuiltIn = true)]
    internal static string SetLocal(string name, string value, bool local) => throw new NotSupportedException();

    /// <summary>Acquires an exclusive advisory lock until the transaction ends.</summary>
    [DbFunction("pg_advisory_xact_lock", IsBuiltIn = true)]
    internal static string? TransactionLock(long key) => throw new NotSupportedException();

    /// <summary>Acquires a transaction lock in the independent two-key advisory lock space.</summary>
    [DbFunction("pg_advisory_xact_lock", IsBuiltIn = true)]
    internal static string? PairLock(int high, int low) => throw new NotSupportedException();

    /// <summary>Holds shared access to a guild until the transaction ends.</summary>
    [DbFunction("pg_advisory_xact_lock_shared", IsBuiltIn = true)]
    internal static string? SharedLock(long key) => throw new NotSupportedException();

    /// <summary>Attempts to retain an exclusive session lease.</summary>
    [DbFunction("pg_try_advisory_lock", IsBuiltIn = true)]
    internal static bool TryLease(long key) => throw new NotSupportedException();

    /// <summary>Schedules delivery of a notification after commit.</summary>
    [DbFunction("pg_notify", IsBuiltIn = true)]
    internal static string? Notify(string channel, string payload) => throw new NotSupportedException();

    /// <summary>Reads the PostgreSQL statement timestamp.</summary>
    [DbFunction("statement_timestamp", IsBuiltIn = true)]
    internal static DateTimeOffset StatementTime() => throw new NotSupportedException();
}
