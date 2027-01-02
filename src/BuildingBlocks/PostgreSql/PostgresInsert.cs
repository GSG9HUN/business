using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MelodiasMario.PostgreSql;

/// <summary>Handles concurrent first inserts without hiding violations of unrelated database constraints.</summary>
internal static class PostgresInsert
{
    /// <summary>
    /// Returns a tracked existing row or a detached new row, retrying the lookup if a concurrent insert wins the unique key.
    /// The context must have no other pending changes.
    /// </summary>
    internal static async Task<(TEntity Row, bool Inserted)> GetOrInsertAsync<TEntity>(
        this DbContext db,
        Expression<Func<TEntity, bool>> matches,
        TEntity candidate,
        string constraint,
        CancellationToken cancellationToken
    ) where TEntity : class
    {
        var rows = db.Set<TEntity>().AsTracking();
        var existing = await rows.SingleOrDefaultAsync(matches, cancellationToken);

        while (existing is null)
        {
            var inserted = await db.TryInsertAsync(candidate, constraint, cancellationToken);

            if (inserted)
            {
                return (candidate, true);
            }

            // The winning row may have been deleted again before this read.
            existing = await rows.SingleOrDefaultAsync(matches, cancellationToken);
        }

        return (existing, false);
    }

    /// <summary>Inserts a single row. Returns false only when another writer already inserted the same unique key.</summary>
    internal static async Task<bool> TryInsertAsync<TEntity>(
        this DbContext db,
        TEntity entity,
        string constraint,
        CancellationToken cancellationToken
    ) where TEntity : class
    {
        var entry = db.Add(entity);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            } conflict && conflict.ConstraintName == constraint)
        {
            // EF rolls back to its savepoint when a caller owns the transaction.
            return false;
        }
        finally
        {
            entry.State = EntityState.Detached;
        }
    }
}
