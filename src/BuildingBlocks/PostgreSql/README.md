# PostgreSql

Shared EF Core mappings for PostgreSQL session functions and concurrent inserts.

## Overview

- Each service compiles these internal helpers into its own Persistence assembly.
- Each service owns its database model, transactions, connection configuration and migrations.
- The mappings read the effective role from `pg_catalog.pg_roles` even when application tables are empty.

## Persistence helpers

### Pg

**Purpose:** Registers PostgreSQL functions for use inside LINQ expressions. The function bodies cannot be invoked in client-side code.

**Usage:**

```csharp
modelBuilder.ConfigurePostgreSql();
```

---

### PostgresInsert

**Purpose:** Saves a single new entity and recognizes a concurrent insert only for the specified unique constraint. Use a context without other pending writes. Within a transaction, EF uses its automatic savepoint to roll back a failed insert. `GetOrInsertAsync` returns a tracked existing row or the newly inserted detached entity and repeats the lookup if another writer inserts the same key first.

## Related Components

- `RuntimeRole.cs` and `RuntimeRoleConfiguration.cs` map the read-only role catalog.
- [Service database ownership](../../../docs/architecture/Microservices.md#database-access) describes context lifetimes and locking.
