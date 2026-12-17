# MiniORM

MiniORM is a lightweight .NET 8 object-relational mapper built to provide a small, understandable alternative to Entity Framework Core.

It supports convention-based mapping, CRUD operations, fluent SQL-like queries, parameterized SQL, transactions, async APIs, batch operations, schema generation, raw SQL, and multiple database providers.

## Why this project?

MiniORM focuses on a simple mental model:

- `Database` is the main entry point.
- Queries use readable SQL-like conditions instead of expression trees.
- CRUD operations execute immediately.
- Database-specific behavior is isolated behind providers.
- SQL values are parameterized to reduce SQL injection risk.

## Requirements

- .NET 8 SDK
- Git, if cloning the repository
- SQL Server only if you want to run the live Blog API sample

Check the installed SDK:

```powershell
dotnet --version
```

## Quick start: run the tests

The test suite is the recommended first demonstration because it does not require a database server.

From the repository root:

```powershell
dotnet restore .\MiniORM.sln
dotnet test .\MiniORM.sln -c Release
```

The tests cover querying, CRUD, mapping, SQL generation, parameterization, transactions, async APIs, batch operations, schema generation, materialization, and provider behavior.

To run only the unit tests:

```powershell
dotnet test .\tests\MiniORM.UnitTests\MiniORM.UnitTests.csproj
```

To run a focused group of tests:

```powershell
dotnet test .\tests\MiniORM.UnitTests\MiniORM.UnitTests.csproj --filter "FullyQualifiedName~Query"
dotnet test .\tests\MiniORM.UnitTests\MiniORM.UnitTests.csproj --filter "FullyQualifiedName~Sql"
dotnet test .\tests\MiniORM.UnitTests\MiniORM.UnitTests.csproj --filter "FullyQualifiedName~Transactions"
```

## Basic library usage

Create a `Database` instance with a connection string and provider:

```csharp
using MiniORM;
using MiniORM.SqlServer;

using var db = new Database(
    connectionString,
    new SqlServerProvider());

var adults = db.Query<User>()
    .Where("Age >= @minimumAge", new { minimumAge = 18 })
    .OrderBy("Name")
    .List();
```

CRUD operations are direct and explicit:

```csharp
var user = new User
{
    Name = "Asha",
    Email = "asha@example.com"
};

db.Insert(user);

user.Name = "Asha Sharma";
db.Update(user);

var loaded = db.Get<User>(user.Id);
db.Delete<User>(user.Id);
```

Transactions and async operations are also supported:

```csharp
await db.TransactionAsync(async () =>
{
    await db.InsertAsync(user);
    await db.InsertAsync(order);
});
```

The exact available APIs can be explored in `src/MiniORM/Database.cs` and `src/MiniORM/Query/Query.cs`.

## Provider support

The repository contains separate provider projects:

- SQL Server: `src/MiniORM.SqlServer`
- SQLite: `src/MiniORM.SQLite`
- PostgreSQL: `src/MiniORM.PostgreSQL`

The SQL Server provider is included in `MiniORM.sln` and is currently the verified provider used by the sample API. SQLite and PostgreSQL provider projects are present in the repository, but their current implementations are not yet compatible with the latest provider interface, so they should be treated as work in progress.

## Live demonstration: Blog API

The repository includes a minimal ASP.NET Core API in `samples/BlogApi`. It demonstrates how MiniORM can be used inside an application service to implement user and blog-post endpoints.

The API provides:

- `GET /users`
- `GET /users/{id}`
- `POST /users`
- `PUT /users/{id}`
- `DELETE /users/{id}`
- `GET /posts`
- `GET /posts/{id}`
- `POST /posts`
- `PUT /posts/{id}`
- `DELETE /posts/{id}`
- `GET /posts/user/{userId}`

### Run the API

The sample uses SQL Server. Start SQL Server and make sure the connection string in `samples/BlogApi/appsettings.json` points to an available database:

```json
{
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=BlogDb;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

Build and run the API:

```powershell
dotnet build .\samples\BlogApi\BlogApi.csproj -c Release
dotnet run --project .\samples\BlogApi\BlogApi.csproj
```

The application prints its local HTTP/HTTPS URL. Use that URL in the following requests. For example:

```powershell
Invoke-RestMethod http://localhost:5000/users

Invoke-RestMethod `
  -Method Post `
  -Uri http://localhost:5000/users `
  -ContentType "application/json" `
  -Body '{"username":"asha","email":"asha@example.com"}'
```

The database tables can be created through the `BlogService.InitializeDatabaseAsync` method in `samples/BlogApi/BlogService.cs` before making requests.

## Suggested interviewer walkthrough

1. Start with the no-infrastructure demo:

   ```powershell
   dotnet test .\MiniORM.sln -c Release
   ```

2. Explain the public API in `src/MiniORM/Database.cs` and `src/MiniORM/Query/Query.cs`.
3. Show parameterized SQL generation in `src/MiniORM/Sql/SqlGenerator.cs` and `src/MiniORM/Sql/ParameterBuilder.cs`.
4. Show provider abstraction in `src/MiniORM/Providers/ISqlProvider.cs` and the provider projects.
5. Open representative tests such as:
   - `tests/MiniORM.UnitTests/Query/QueryFluentApiTests.cs`
   - `tests/MiniORM.UnitTests/Sql/SqlGeneratorTests.cs`
   - `tests/MiniORM.UnitTests/Crud/CrudInsertTests.cs`
   - `tests/MiniORM.IntegrationTests/TransactionTests.cs`
6. If SQL Server is available, run the `BlogApi` and demonstrate the HTTP endpoints.

## Project structure

```text
src/
  MiniORM/                 Core ORM library
  MiniORM.SqlServer/       SQL Server provider
  MiniORM.SQLite/          SQLite provider
  MiniORM.PostgreSQL/      PostgreSQL provider

tests/
  MiniORM.UnitTests/       Unit and behavior tests
  MiniORM.IntegrationTests Integration-style tests

samples/
  BlogApi/                 ASP.NET Core demonstration API
```

## Build the solution

```powershell
dotnet build .\MiniORM.sln -c Release
```

## License

This project is intended as a portfolio and learning project.
