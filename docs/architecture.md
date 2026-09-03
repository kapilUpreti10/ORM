# MiniORM Architecture

## Overview

MiniORM is a lightweight, convention-based ORM designed with simplicity as the primary goal. Unlike Entity Framework Core, which exposes a complex API surface with concepts like `DbContext`, `DbSet<T>`, `ChangeTracker`, and `IQueryable<T>` expression trees, MiniORM provides a straightforward, immediate-execution model.

## Core Philosophy

```
EF Core: Powerful + Feature-rich + Complex
MiniORM: Simple API + Clean syntax + Understandable internals
```

### Key Design Principles

1. **Immediacy** - Operations execute immediately, no `SaveChanges()` required
2. **Simplicity** - String-based conditions instead of expression trees
3. **Convention over Configuration** - Sensible defaults, configure only when needed
4. **Explicit over Implicit** - Relationships are explicit queries, not magic navigation properties
5. **Safety** - Parameterized queries by default, identifier validation

## Architecture Layers

```
┌─────────────────────────────────────────────────────────────────┐
│                        PUBLIC API LAYER                          │
│  Database │ Query<T> │ Insert │ Update │ Delete │ Transaction   │
└───────────────────────────────┬─────────────────────────────────┘
                                │
┌───────────────────────────────▼─────────────────────────────────┐
│                       CORE SERVICES LAYER                        │
├─────────────┬─────────────┬─────────────┬───────────────────────┤
│ Metadata    │ Query       │ SQL         │ Materializer          │
│ Cache       │ Builder     │ Generator   │                       │
└─────────────┴─────────────┴──────┬──────┴───────────────────────┘
                                   │
┌──────────────────────────────────▼───────────────────────────────┐
│                      PROVIDER ABSTRACTION                        │
│              ISqlProvider (Dialect, Parameters, Types)           │
└──────────────────────────────────┬───────────────────────────────┘
                                   │
┌──────────────────────────────────▼───────────────────────────────┐
│                        ADO.NET LAYER                             │
│         Connection │ Command │ Parameter │ DataReader            │
└──────────────────────────────────────────────────────────────────┘
```

## Component Responsibilities

### Public API Components

| Component | Responsibility |
|-----------|---------------|
| `Database` | Entry point, connection management, CRUD operations |
| `IDatabase` | Interface for testing/mocking |
| `IQuery<T>` | Fluent query builder interface |
| `DatabaseConfiguration` | Static configuration entry point |

### Internal Components

| Component | Responsibility |
|-----------|---------------|
| `QueryModel` | Immutable representation of a query being built |
| `EntityMetadata` | Cached mapping between entity type and table |
| `PropertyMetadata` | Mapping between property and column |
| `MetadataCache` | Thread-safe cache of entity metadata |
| `MetadataBuilder` | Reflection-based metadata extraction |
| `SqlGenerator` | QueryModel → SQL string + parameters |
| `Materializer<T>` | DataReader → Entity objects |
| `IdentifierValidator` | SQL injection protection for identifiers |
| `ISqlProvider` | Database-specific SQL dialect |

## Data Flow

### Query Execution Flow

```
db.Query<User>()
    .Where("Age > @age", new { age = 18 })
    .OrderBy("Name")
    .List()
         │
         ▼
┌─────────────────────────────────────────────────────────────┐
│ 1. Query<T> created with Database reference                 │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 2. Where() creates new QueryModel with condition            │
│    - Condition: "Age > @age"                                 │
│    - Parameters: { age = 18 }                                │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 3. OrderBy() creates new QueryModel with ordering           │
│    - Column: "Name", Descending: false                      │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 4. List() triggers execution                                │
│    - Get EntityMetadata for User                            │
│    - SqlGenerator builds SELECT statement                    │
│    - ParameterBuilder creates safe parameters               │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 5. ADO.NET execution                                        │
│    - Open connection (or reuse from transaction)            │
│    - Create command with SQL + parameters                   │
│    - ExecuteReader                                          │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 6. Materialization                                          │
│    - Materializer<User> reads DataReader                    │
│    - Creates User objects, sets properties                  │
│    - Returns List<User>                                      │
└─────────────────────────────────────────────────────────────┘
```

### Insert Flow

```
db.Insert(user)
      │
      ▼
┌─────────────────────────────────────────────────────────────┐
│ 1. Get EntityMetadata for User type                         │
│    - Table: "Users"                                         │
│    - Key: "Id" (auto-generated)                             │
│    - Non-key columns: Name, Age, Email                      │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 2. Build INSERT SQL                                         │
│    INSERT INTO [Users] ([Name], [Age], [Email])             │
│    VALUES (@p0, @p1, @p2);                                  │
│    SELECT SCOPE_IDENTITY(); -- SQL Server                   │
│                                                             │
│    Parameters extracted from entity properties              │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 3. Execute and retrieve generated ID                        │
│    - ExecuteScalar                                          │
│    - Set entity.Id = generatedId                            │
└─────────────────────────────────────────────────────────────┘
```

## Conventions

### Table Name Resolution

1. `[Table("name")]` attribute if present
2. Fluent configuration if `Database.Configure<T>(x => x.Table("name"))` was called
3. Pluralized class name: `User` → `Users`

### Primary Key Resolution

1. `[Key]` attribute if present
2. Fluent configuration if `Database.Configure<T>(x => x.Key(...))` was called
3. Property named `Id` or `{ClassName}Id` (case-insensitive)

### Column Name Resolution

1. `[Column("name")]` attribute if present
2. Fluent configuration if `Database.Configure<T>(x => x.Column(...))` was called
3. Property name as-is

### Ignored Properties

Properties marked with `[NotMapped]` are excluded from mapping.

## SQL Injection Protection

### Values → Parameters

All user-provided values are passed as ADO.NET parameters, never interpolated into SQL:

```csharp
.Where("Age > @age", new { age = 18 })
// Generates: WHERE Age > @p0
// Parameter: @p0 = 18
```

### Identifiers → Validation

Column and table names cannot be parameterized, so they are validated:

```csharp
.OrderBy("Name")
// Validates "Name" matches pattern: ^[A-Za-z_][A-Za-z0-9_]*$
// Then quotes: ORDER BY [Name]
```

The `IdentifierValidator` ensures identifiers:
- Start with a letter or underscore
- Contain only letters, numbers, and underscores
- Don't contain SQL keywords or special characters

## Provider Architecture

The `ISqlProvider` interface abstracts database-specific behavior:

```csharp
public interface ISqlProvider
{
    string Name { get; }
    string ParameterPrefix { get; }
    string QuoteIdentifier(string identifier);
    DbConnection CreateConnection(string connectionString);
    DbParameter CreateParameter(string name, object? value);
    string GenerateSelect(...);
    string GenerateInsert(...);
    string GenerateUpdate(...);
    string GenerateDelete(...);
    // ...
}
```

This allows:
- SQL Server: `[Brackets]`, `@parameters`, `SCOPE_IDENTITY()`
- PostgreSQL: `"quotes"`, `:parameters`, `RETURNING`
- SQLite: `"quotes"`, `@parameters`, `last_insert_rowid()`
- MySQL: `` `backticks` ``, `@parameters`, `LAST_INSERT_ID()`

## Threading and Concurrency

- `MetadataCache` uses `ConcurrentDictionary` for thread-safe caching
- `Query<T>` is immutable - each method returns a new instance
- `Database` is not thread-safe - create per request or use synchronization

## Memory Management

- `Database` implements `IDisposable` and `IAsyncDisposable`
- Connections are closed immediately after use (unless in transaction)
- Metadata is cached once per entity type
- No change tracking means no hidden memory accumulation

## Comparison with EF Core

| Aspect | MiniORM | EF Core |
|--------|---------|---------|
| **Setup** | `new Database(connectionString)` | DbContext subclass + options |
| **Insert** | `db.Insert(user)` | `db.Add(user); db.SaveChanges()` |
| **Query** | `.Where("Age > @age", new { age = 18 })` | `.Where(u => u.Age > 18)` |
| **Relationships** | Explicit queries | Navigation properties + Include |
| **Change Tracking** | None (optional later) | Automatic, required |
| **Unit of Work** | No | Yes (SaveChanges) |
| **Transactions** | Explicit `db.Transaction(() => {})` | Implicit or explicit |
| **Migrations** | Simple schema generation (planned) | Full migration system |

## What MiniORM Does NOT Have

Intentionally omitted features:

- **Lazy Loading** - Requires proxies/IL weaving
- **Expression Tree Queries** - Complex to implement, debug, and understand
- **Navigation Properties** - Magic relationship loading adds complexity
- **Full Migration System** - Schema generation is simpler for v1
- **Change Tracking** - Adds memory overhead and hidden behavior
- **Identity Map** - Most applications don't need it
- **Complex Type Mapping** - Value objects, owned entities
- **Inheritance Strategies** - TPH/TPT/TPC

These features may be added later if there's a clear need and a simple API can be designed.

## Development Phases

See the main project documentation for the complete roadmap.
