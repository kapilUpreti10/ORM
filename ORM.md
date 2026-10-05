
MiniORM — A Simpler Alternative to Entity Framework Core

1. Philosophy

EF Core's approach: Powerful + Feature-rich + Complex
Our approach: Simple API + Clean syntax + Understandable internals

We're not building an EF Core clone with renamed classes. We're redesigning the developer experience from first principles:

┌────────────────┬──────────────────────────────────┬─────────────────────────┐
│     Aspect     │             EF Core              │         MiniORM         │
├────────────────┼──────────────────────────────────┼─────────────────────────┤
│ Learning curve │ Steep                            │ Gentle                  │
├────────────────┼──────────────────────────────────┼─────────────────────────┤
│ API surface    │ Large                            │ Small                   │
├────────────────┼──────────────────────────────────┼─────────────────────────┤
│ Configuration  │ Extensive                        │ Convention-first        │
├────────────────┼──────────────────────────────────┼─────────────────────────┤
│ Query syntax   │ Expression trees                 │ Simple SQL-like strings │
├────────────────┼──────────────────────────────────┼─────────────────────────┤
│ Save pattern   │ Unit of Work                     │ Immediate operations    │
├────────────────┼──────────────────────────────────┼─────────────────────────┤
│ Mental model   │ Change tracker, DbContext, DbSet │ Database, Query         │
└────────────────┴──────────────────────────────────┴─────────────────────────┘

---

2. Proposed Public API

Core Entry Point

var db = new Database(connectionString);

Query Operations

// List all
var users = db.Query<User>().List();

// Filter
var users = db.Query<User>()
    .Where("Age > @age", new { age = 18 })
    .List();

// Order and paginate
var users = db.Query<User>()
    .OrderBy("Name")
    .Skip(20)
    .Take(10)
    .List();

// Single results
var user = db.Query<User>().Where("Id = @id", new { id = 5 }).First();
var user = db.Query<User>().Where("Id = @id", new { id = 5 }).Single();

// Aggregates
int count = db.Query<User>().Count();
bool exists = db.Query<User>().Where("Email = @email", new { email = "test@test.com" }).Exists();

// Projection
var users = db.Query<User>().Select("Id", "Name").List();

CRUD Operations

// Insert (immediately executes)
db.Insert(user);

// Get by ID
var user = db.Get<User>(5);

// Update (immediately executes)
user.Name = "John";
db.Update(user);

// Delete
db.Delete(user);           // by entity
db.Delete<User>(5);        // by ID

Transactions

db.Transaction(() =>
{
    db.Insert(user);
    db.Insert(order);
});

Raw SQL Escape Hatch

var users = db.Sql<User>("SELECT * FROM Users WHERE Age > @age", new { age = 18 });
db.Execute("UPDATE Users SET Name = @name WHERE Id = @id", new { name = "John", id = 1 });

Configuration (when conventions aren't enough)

Database.Configure<User>(x =>
{
    x.Table("users");
    x.Key("Id");
    x.Column(u => u.Name, "user_name");
});

---

3. How We Differ from EF Core

EF Core Style

public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Order> Orders { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .ToTable("users")
            .HasKey(u => u.Id);

        modelBuilder.Entity<User>()
            .Property(u => u.Name)
            .HasColumnName("user_name")
            .IsRequired()
            .HasMaxLength(100);
    }
}

// Usage
using var db = new AppDbContext(options);

db.Users.Add(user);
await db.SaveChangesAsync();

var users = await db.Users
    .Where(u => u.Age > 18)
    .Include(u => u.Orders)
    .ThenInclude(o => o.Items)
    .AsNoTracking()
    .ToListAsync();

MiniORM Style

// No DbContext subclass needed
var db = new Database(connectionString);

// Immediate operations
db.Insert(user);

// Simple queries
var users = db.Query<User>()
    .Where("Age > @age", new { age = 18 })
    .List();

// Relationships are explicit, not magical
var orders = db.Query<Order>()
    .Where("UserId = @id", new { id = user.Id })
    .List();

Key Differences

┌─────────────────┬─────────────────────────────────┬──────────────────────────┐
│     Feature     │             EF Core             │         MiniORM          │
├─────────────────┼─────────────────────────────────┼──────────────────────────┤
│ Setup           │ Create DbContext class          │ Create Database instance │
├─────────────────┼─────────────────────────────────┼──────────────────────────┤
│ Insert          │ Add() + SaveChanges()           │ Insert() - done          │
├─────────────────┼─────────────────────────────────┼──────────────────────────┤
│ Query           │ Expression trees + IQueryable   │ SQL-like strings         │
├─────────────────┼─────────────────────────────────┼──────────────────────────┤
│ Relationships   │ Navigation properties + Include │ Explicit queries         │
├─────────────────┼─────────────────────────────────┼──────────────────────────┤
│ Change tracking │ Automatic + required            │ None (optional later)    │
├─────────────────┼─────────────────────────────────┼──────────────────────────┤
│ Configuration   │ Fluent API in OnModelCreating   │ Simple Configure<T>()    │
├─────────────────┼─────────────────────────────────┼──────────────────────────┤
│ Learning        │ Complex mental model            │ Intuitive operations     │
└─────────────────┴─────────────────────────────────┴──────────────────────────┘

---

4. Internal Architecture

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

Key Components

┌──────────────────┬─────────────────────────────────────────────────────┐
│    Component     │                   Responsibility                    │
├──────────────────┼─────────────────────────────────────────────────────┤
│ Database         │ Entry point, connection management, CRUD operations │
├──────────────────┼─────────────────────────────────────────────────────┤
│ Query<T>         │ Fluent query builder, accumulates query state       │
├──────────────────┼─────────────────────────────────────────────────────┤
│ MetadataCache    │ Entity → Table/Column mapping (cached)              │
├──────────────────┼─────────────────────────────────────────────────────┤
│ QueryBuilder     │ Builds QueryModel from fluent API                   │
├──────────────────┼─────────────────────────────────────────────────────┤
│ SqlGenerator     │ QueryModel → SQL string + parameters                │
├──────────────────┼─────────────────────────────────────────────────────┤
│ Materializer<T>  │ DataReader → Entity objects                         │
├──────────────────┼─────────────────────────────────────────────────────┤
│ ISqlProvider     │ Database-specific SQL dialect                       │
├──────────────────┼─────────────────────────────────────────────────────┤
│ ParameterBuilder │ Safe parameter creation                             │
└──────────────────┴─────────────────────────────────────────────────────┘

---

5. Complete Project Structure

MiniORM/
│
├── src/
│   ├── MiniORM/
│   │   ├── MiniORM.csproj
│   │   │
│   │   ├── Database.cs                    # Main entry point
│   │   ├── IDatabase.cs                   # Interface for testing/mocking
│   │   │
│   │   ├── Query/
│   │   │   ├── Query.cs                   # Query<T> implementation
│   │   │   ├── QueryModel.cs              # Internal query representation
│   │   │   ├── IQueryBuilder.cs           # Query builder interface
│   │   │   └── QueryBuilder.cs            # Builds QueryModel
│   │   │
│   │   ├── Metadata/
│   │   │   ├── EntityMetadata.cs          # Table, key, properties info
│   │   │   ├── PropertyMetadata.cs        # Column mapping info
│   │   │   ├── MetadataCache.cs           # Cached metadata by type
│   │   │   └── MetadataBuilder.cs         # Reflection-based metadata builder
│   │   │
│   │   ├── Mapping/
│   │   │   ├── Mapper.cs                  # Coordinates mapping
│   │   │   ├── TableNameResolver.cs       # Class → Table name
│   │   │   └── ColumnNameResolver.cs      # Property → Column name
│   │   │
│   │   ├── Materialization/
│   │   │   ├── IMaterializer.cs           # DataReader → Entity
│   │   │   ├── Materializer.cs            # Reflection-based materializer
│   │   │   └── MaterializerCache.cs       # Cached compiled materializers
│   │   │
│   │   ├── Sql/
│   │   │   ├── ISqlGenerator.cs           # QueryModel → SQL
│   │   │   ├── SqlGenerator.cs            # Base SQL generator
│   │   │   ├── ParameterBuilder.cs        # Safe parameter creation
│   │   │   └── IdentifierValidator.cs     # SQL injection protection
│   │   │
│   │   ├── Providers/
│   │   │   ├── ISqlProvider.cs            # Database dialect interface
│   │   │   ├── SqlProviderBase.cs         # Common provider logic
│   │   │   └── SqlServerProvider.cs       # SQL Server implementation
│   │   │
│   │   ├── Transactions/
│   │   │   ├── TransactionScope.cs        # Transaction wrapper
│   │   │   └── ITransactionManager.cs     # Transaction management
│   │   │
│   │   ├── Configuration/
│   │   │   ├── EntityConfiguration.cs     # Fluent configuration
│   │   │   └── ConfigurationCache.cs      # Stores configurations
│   │   │
│   │   ├── Attributes/
│   │   │   ├── TableAttribute.cs          # [Table("users")]
│   │   │   ├── KeyAttribute.cs            # [Key]
│   │   │   ├── ColumnAttribute.cs         # [Column("user_name")]
│   │   │   └── NotMappedAttribute.cs      # [NotMapped]
│   │   │
│   │   ├── Exceptions/
│   │   │   ├── OrmException.cs            # Base exception
│   │   │   ├── MappingException.cs        # Mapping errors
│   │   │   ├── QueryException.cs          # Query errors
│   │   │   └── ConfigurationException.cs  # Configuration errors
│   │   │
│   │   └── Logging/
│   │       ├── ILogger.cs                 # Logging interface
│   │       └── ConsoleLogger.cs           # Simple console logger
│   │
│   └── MiniORM.SqlServer/
│       ├── MiniORM.SqlServer.csproj
│       └── SqlServerProvider.cs           # SQL Server-specific provider
│
├── tests/
│   ├── MiniORM.UnitTests/
│   │   ├── MiniORM.UnitTests.csproj
│   │   ├── MetadataTests/
│   │   ├── QueryBuilderTests/
│   │   ├── SqlGeneratorTests/
│   │   └── MaterializerTests/
│   │
│   └── MiniORM.IntegrationTests/
│       ├── MiniORM.IntegrationTests.csproj
│       ├── DatabaseTests.cs
│       ├── QueryTests.cs
│       ├── CrudTests.cs
│       └── TransactionTests.cs
│
├── samples/
│   └── BlogApi/
│       ├── Program.cs
│       ├── Models/
│       │   ├── User.cs
│       │   ├── Post.cs
│       │   └── Comment.cs
│       └── Services/
│           └── BlogService.cs
│
└── MiniORM.sln

---

6. Data Flow Diagrams

Query Flow

db.Query<User>()
    .Where("Age > @age", new { age = 18 })
    .OrderBy("Name")
    .List()
         │
         ▼
┌─────────────────────────────────────────────────────────────┐
│ 1. Query<T> created with Database reference                 │
│    - Stores empty QueryModel                                │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 2. Where() adds condition to QueryModel                     │
│    - Stores: "Age > @age", parameters: { age = 18 }         │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 3. OrderBy() adds ordering to QueryModel                    │
│    - Stores: "Name"                                         │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 4. List() triggers execution                                │
│    - Gets EntityMetadata for User from cache                │
│    - SqlGenerator builds:                                   │
│      SELECT [Id], [Name], [Age], [Email]                    │
│      FROM [Users]                                           │
│      WHERE [Age] > @p0                                      │
│      ORDER BY [Name]                                        │
│    - ParameterBuilder creates: @p0 = 18                     │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 5. ADO.NET execution                                        │
│    - Open connection                                        │
│    - Create command with SQL + parameters                   │
│    - ExecuteReader                                          │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 6. Materialization                                          │
│    - Materializer<User> reads DataReader                    │
│    - Creates User objects, sets properties                  │
│    - Returns List<User>                                     │
└─────────────────────────────────────────────────────────────┘

Insert Flow

db.Insert(user)
      │
      ▼
┌─────────────────────────────────────────────────────────────┐
│ 1. Get EntityMetadata for User type                         │
│    - Table: "Users"                                         │
│    - Key: "Id" (auto-generated)                             │
│    - Columns: Name, Age, Email                              │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 2. Build INSERT SQL                                         │
│    INSERT INTO [Users] ([Name], [Age], [Email])             │
│    VALUES (@p0, @p1, @p2);                                  │
│    SELECT SCOPE_IDENTITY();                                 │
│                                                             │
│    Parameters:                                              │
│    @p0 = "John", @p1 = 25, @p2 = "john@test.com"           │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 3. Execute and retrieve generated ID                        │
│    - ExecuteScalar                                          │
│    - Get returned identity value                            │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 4. Set ID on entity                                         │
│    user.Id = generatedId                                    │
└─────────────────────────────────────────────────────────────┘

Update Flow

db.Update(user)
      │
      ▼
┌─────────────────────────────────────────────────────────────┐
│ 1. Get EntityMetadata for User type                         │
│    - Identify primary key: Id                               │
│    - Identify updatable columns: Name, Age, Email           │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 2. Build UPDATE SQL                                         │
│    UPDATE [Users]                                           │
│    SET [Name] = @p0, [Age] = @p1, [Email] = @p2             │
│    WHERE [Id] = @p3;                                        │
│                                                             │
│    Parameters:                                              │
│    @p0 = "John", @p1 = 25, @p2 = "john@test.com"           │
│    @p3 = 5 (primary key)                                    │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 3. Execute                                                  │
│    - ExecuteNonQuery                                        │
│    - Verify rows affected > 0                               │
└─────────────────────────────────────────────────────────────┘

Delete Flow

db.Delete<User>(5)
      │
      ▼
┌─────────────────────────────────────────────────────────────┐
│ 1. Get EntityMetadata for User type                         │
│    - Table: "Users"                                         │
│    - Primary key: Id                                        │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 2. Build DELETE SQL                                         │
│    DELETE FROM [Users]                                      │
│    WHERE [Id] = @p0;                                        │
│                                                             │
│    Parameters:                                              │
│    @p0 = 5                                                  │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│ 3. Execute                                                  │
│    - ExecuteNonQuery                                        │
│    - Verify rows affected > 0                               │
└─────────────────────────────────────────────────────────────┘

---

7. Major Design Decisions

Decision 1: No Unit of Work / SaveChanges Pattern

EF Core approach:
db.Users.Add(user);
db.Orders.Add(order);
db.SaveChanges(); // All or nothing

Our approach:
db.Insert(user);
db.Insert(order);
// Each operation executes immediately

Advantages:
- Simpler mental model: one operation = one database round-trip
- Easier to understand what happens when
- No hidden state tracking
- Errors surface immediately

Disadvantages:
- No automatic batching of operations
- Each operation is a separate transaction (unless explicitly wrapped)
- No "pending changes" concept

For transactional behavior:
db.Transaction(() =>
{
    db.Insert(user);
    db.Insert(order);
});

This makes transactions explicit and intentional rather than automatic.

---

Decision 2: String-Based Where Clauses

EF Core approach:
.Where(u => u.Age > 18 && u.Country == "Nepal")

Our approach:
.Where("Age > @age AND Country = @country", new { age = 18, country = "Nepal" })

Why:
- Expression trees are complex to implement and debug
- Developers already know SQL-like syntax
- Easier to debug: the query is visible
- Still safe: values are parameterized, identifiers are validated

Security:
- Values → Parameters (prevents SQL injection)
- Identifiers → Validated against metadata (prevents invalid column names)

---

Decision 3: No Automatic Change Tracking

EF Core approach:
- Tracks all loaded entities
- Detects property changes
- Generates UPDATE statements automatically

Our approach:
- No tracking by default
- db.Update(user) updates ALL columns
- Simpler, more predictable

Optional tracking later:
db.Track(user); // Optional feature
// ... changes made ...
db.SaveChanges(); // Only changed columns updated

Why skip it initially:
- Complex to implement correctly
- Adds memory overhead
- Most applications don't need it
- Makes behavior less predictable

---

Decision 4: No Navigation Properties / Automatic Relationship Loading

EF Core approach:
public class User
{
    public int Id { get; set; }
    public ICollection<Order> Orders { get; set; } // Navigation property
}

var user = db.Users.Include(u => u.Orders).First();

Our approach:
public class User
{
    public int Id { get; set; }
    // No navigation properties
}

var user = db.Get<User>(1);
var orders = db.Query<Order>()
    .Where("UserId = @id", new { id = user.Id })
    .List();

Why:
- Navigation properties add complexity
- Lazy loading requires proxies or runtime IL generation
- Eager loading (.Include) is complex to implement
- Explicit queries are clearer and more predictable
- Easy to understand what SQL will run

Optional helper (implemented in Phase 11):
// Explicit — you specify the parent key and related FK:
var orders = db.Related<Order, User>(user, u => u.Id, o => o.UserId);

// Convention — the relationship is resolved from [ForeignKey] or the {Entity}Id naming:
var orders = db.Related<Order, User>(user);

---

Decision 5: Convention Over Configuration

Defaults:
- User class → Users table (pluralized)
- Id property → Primary key
- Property Name → Column Name (same name)

Only configure when needed:
[Table("tbl_users")]
public class User
{
    [Key]
    public int UserId { get; set; }

    [Column("user_name")]
    public string Name { get; set; }
}

Or fluent configuration:
Database.Configure<User>(x =>
{
    x.Table("tbl_users");
    x.Key("UserId");
    x.Column(u => u.Name, "user_name");
});

---

Decision 6: Provider Architecture from Day One

Why:
- Don't want SQL Server-specific code scattered throughout
- Enable future: PostgreSQL, SQLite, MySQL
- Clean separation of concerns

Interface:
public interface ISqlProvider
{
    string QuoteIdentifier(string identifier);
    string ParameterPrefix { get; }
    string GenerateSelect(string table, string[] columns, string where, string orderBy, int? skip, int? take);
    string GenerateInsert(string table, string[] columns, string[] parameters, bool returnIdentity);
    string GenerateUpdate(string table, string[] columns, string[] parameters, string whereClause);
    string GenerateDelete(string table, string whereClause);
    // ...
}

---

Decision 7: Immutable / Fluent Query Builder

var baseQuery = db.Query<User>().Where("Age > @age", new { age = 18 });

var adults = baseQuery.OrderBy("Name").List();       // Original unchanged
var seniors = baseQuery.Where("Age > @age2", new { age2 = 65 }).List();

Why:
- Safe to reuse query parts
- Predictable behavior
- Each method returns new Query<T> with modified QueryModel

---

8. Features We Will NOT Implement Initially

┌───────────────────────┬─────────────────────────────────────────────────────────────┐
│        Feature        │                           Reason                            │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Lazy Loading          │ Requires proxies/IL weaving, adds complexity                │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Complex LINQ Provider │ Expression trees are hard; string-based queries are simpler │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Navigation Properties │ Magic relationship loading is complex; explicit is clearer  │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Full Migration System │ Large feature; schema generation is simpler for v1          │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Change Tracking       │ Adds memory/complexity; optional for later                  │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Identity Map          │ Not needed for most scenarios                               │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Complex Type Mapping  │ Value objects, owned entities add complexity                │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Inheritance Mapping   │ TPH/TPT/TPC strategies are complex                          │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Query Caching         │ Optimization for later                                      │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Compiled Queries      │ Optimization for later                                      │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ Spatial Data          │ Niche feature                                               │
├───────────────────────┼─────────────────────────────────────────────────────────────┤
│ JSON Columns          │ Database-specific, can use raw SQL                          │
└───────────────────────┴─────────────────────────────────────────────────────────────┘

---

9. Complete Development Roadmap

Phase 1 — Foundation

- [x] Solution and project structure
- [x] Core interfaces and abstractions
- [x] Exception classes
- [x] Logging infrastructure
- [x] Basic attributes

Phase 2 — Metadata & Mapping

- [x] Entity metadata model
- [x] Metadata cache
- [x] Reflection-based metadata builder
- [x] Convention-based table/column resolution
- [x] Attribute-based configuration

Phase 3 — Database & Provider Abstraction

- [x] Database class skeleton
- [x] Connection management
- [x] ISqlProvider interface
- [x] SqlServerProvider basics
- [x] Parameter building

Phase 4 — Query Builder

- [x] QueryModel
- [x] Query<T> fluent API
- [x] QueryBuilder implementation
- [x] Where, OrderBy, Skip, Take

Phase 5 — SQL Generation

- [x] SqlGenerator
- [x] SELECT generation
- [x] Safe identifier quoting
- [x] Parameter handling
- [x] Pagination SQL

Phase 6 — Materialization

- [x] Materializer<T> interface
- [x] Reflection-based materializer
- [x] Type conversion
- [x] Null handling

Phase 7 — Query Execution

- [x] List(), First(), Single()
- [x] Count(), Exists()
- [x] Error handling
- [x] Logging

Phase 8 — CRUD Operations

- [x] Insert
- [x] Get by ID
- [x] Update
- [x] Delete
- [x] Identity retrieval

Phase 9 — Transactions

- [x] Transaction API
- [x] Begin/Commit/Rollback
- [x] Error handling

Phase 10 — Async API

- [x] Async versions of all operations
- [x] CancellationToken support
- [x] True async ADO.NET usage

Phase 11 — Relationships

- [x] Foreign key awareness
- [x] Simple relationship helpers
- [x] Related<T>() method

Phase 12 — Projection & Raw SQL

- [x] Select specific columns
- [x] Sql<T>() for raw queries
- [x] Execute() for commands

Phase 13 — Batch Operations

- [x] InsertMany
- [x] UpdateMany
- [x] DeleteMany

Phase 14 — Configuration API

- [x] Fluent configuration
- [x] Configuration cache
- [x] Validation

Phase 15 — Schema Generation

- [x] CreateTables()
- [x] Basic DDL generation

Phase 16 — Testing & Documentation

- [x] Unit tests
- [x] Integration tests
- [x] XML documentation
- [x] Sample application

Phase 17 — Performance Optimization

- [ ] Compiled materializers
- [x] Metadata caching optimization
- [x] Benchmarking

Phase 18 — Additional Providers

- [ ] PostgreSQL provider
- [ ] SQLite provider
- [ ] Provider selection API
