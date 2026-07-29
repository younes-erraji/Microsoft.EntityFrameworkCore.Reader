# Microsoft.EntityFrameworkCore.Reader

A minimal, read-only companion to `Microsoft.EntityFrameworkCore.DbContext`.

`ReaderDbContext` gives you the same authoring experience as a normal `DbContext` —
subclass it, declare `DbSet<TEntity>` properties, override `OnModelCreating` — but the
type has no `Add`, `Update`, `Remove`, `AddRange`, `RemoveRange`, or `SaveChanges`
members at all. It isn't a `DbContext` with writes disabled at runtime; it doesn't
inherit from `DbContext`, so those members simply don't exist on it. Queries are
always no-tracking.

This is useful when you want a context that's structurally incapable of writing —
for example, a read replica connection, a reporting/query-side context in a
CQRS-style split, or just an extra safety rail so a given code path can't
accidentally call `SaveChanges`.

## Repository layout

- **`Microsoft.EntityFrameworkCore.Reader/`** — the library itself.
  - `ReaderDbContext.cs` — the abstract base class.
  - `ReaderDbContextRegistration.cs` — `IServiceCollection.AddReaderDbContext<TContext>` DI extension.
- **`EF/`** — an example ASP.NET Core Web API demonstrating usage end-to-end, with a
  write `DbContext` and a `ReaderDbContext` side by side against SQL Server.

## How `ReaderDbContext` works

`ReaderDbContext` wraps a private, internal `DbContext` that does the actual EF Core
work (connection, model, query execution). Your subclass's `DbSet<TEntity>`
properties are discovered via reflection and populated from that internal context,
and the table name for each entity is derived from the `DbSet<TEntity>` property
name — the same convention EF Core itself uses — so a subclass reads from the same
tables a corresponding write `DbContext` would use.

```csharp
public class MyReaderDbContext : ReaderDbContext
{
    public MyReaderDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<Foo> Foos { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Foo>();
    }
}
```

Querying:

```csharp
var foos = await myReaderDbContext.Foos
    .Where(f => f.IsActive)
    .ToListAsync();

// or, generically:
var foosAgain = myReaderDbContext.Set<Foo>().ToList();
```

There is no `Add`, `Update`, `Remove`, or `SaveChanges` — they are not members of
the type, so calling them is a compile error, not a runtime one.

## Registering with dependency injection

```csharp
builder.Services.AddReaderDbContext<MyReaderDbContext>(options =>
    options.UseSqlServer(connectionString));
```

`AddReaderDbContext<TContext>` registers `TContext` as a scoped service, constructed
via the `DbContextOptions` you configure — the same lambda shape as
`IServiceCollection.AddDbContext`.

## Example: `EF` project

The `EF` project is a runnable ASP.NET Core Web API showing a write context and a
reader context used side by side against the same SQL Server database:

- [`WeatherForecastDbContext`](EF/WeatherForecastDbContext.cs) — a normal `DbContext`, used for writes.
- [`WeatherForecastReaderDbContext`](EF/WeatherForecastReaderDbContext.cs) — a `ReaderDbContext` subclass, used for reads.
- [`WeatherForecastController`](EF/Controllers/WeatherForecastController.cs) — exposes both:
  - `POST /WeatherForecast/seed` — inserts sample rows via `WeatherForecastDbContext`.
  - `GET /WeatherForecast` — lists rows via `WeatherForecastReaderDbContext`.
  - `GET /WeatherForecast/{id}` — fetches a single row via `WeatherForecastReaderDbContext`.

### Running the example

The example targets SQL Server LocalDB by default (`(localdb)\mssqllocaldb`), which
ships with Visual Studio / SQL Server tooling on Windows. To point at a different
server, set a `WeatherForecastDb` connection string in `EF/appsettings.json` or
`EF/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "WeatherForecastDb": "Server=...;Database=EfReaderExample;..."
  }
}
```

Then, from the `EF` folder:

```bash
dotnet run
```

The database and table are created automatically on startup via `EnsureCreated()`.
Seed some data, then read it back:

```bash
curl -X POST http://localhost:5299/WeatherForecast/seed
curl http://localhost:5299/WeatherForecast
curl http://localhost:5299/WeatherForecast/1
```

## Requirements

- .NET 9
- `Microsoft.EntityFrameworkCore` 9.0.1 (any relational provider)
