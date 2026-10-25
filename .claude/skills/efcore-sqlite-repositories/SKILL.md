---
name: efcore-sqlite-repositories
description: Replaces the in-memory repositories (InMemoryListingRepository, InMemoryMemberRepository) with EF Core + SQLite implementations of the SAME interfaces (IListingRepository, IMemberRepository), plus DbContext, entity configurations and DI wiring. Use when asked to add persistence, switch from in-memory storage to a database, or prepare the API for integration tests on SQLite. Never modifies Features/ or Domain/.
---

# Scope and hard constraints

"Project folder" = the folder that contains CampusMarket.csproj. All paths below are relative to it.

1. NEVER modify any file under `Features/` or `Domain/`. If something seems to require it, STOP and report the problem instead of editing.
2. The repository interfaces keep their exact signatures and return semantics:
&#x20;  - `AddAsync` returns `false` if an entity with the same Id already exists, otherwise `true`.
&#x20;  - `UpdateAsync` and `DeleteAsync` return `false` if the entity does not exist, otherwise `true`.
&#x20;  - `GetByIdAsync` returns `null` if not found.
&#x20;  - `GetAllAsync` returns an `IReadOnlyList<T>` (empty when nothing exists).
3. Do not add database constraints the in-memory version did not have (no unique indexes, e.g. none on Email). Domain rules stay in the domain.
4. Only write generated code. Do not leave scratch files, smoke-test projects or test code behind.

# Packages

Run: `dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version "10.0.*"`
Do not add any other EF package. Do not use migrations and do not install dotnet-ef.

# Naming

- DbContext: `CampusMarketDbContext`
- Configurations: `<Entity>Configuration` (e.g. `ListingConfiguration`)
- Repositories: `Ef<Entity>Repository` (e.g. `EfListingRepository`)
- DI extension method: `AddPersistence`
- Connection string name: `"Default"`; default database file: `campusmarket.db`

# Folder layout (namespace = folder path, root namespace CampusMarket)

```
Infrastructure/Persistence/CampusMarketDbContext.cs
Infrastructure/Persistence/PersistenceServiceCollectionExtensions.cs
Infrastructure/Persistence/Configurations/ListingConfiguration.cs
Infrastructure/Persistence/Configurations/MemberConfiguration.cs
Infrastructure/Persistence/Configurations/ReservationConfiguration.cs
Infrastructure/Persistence/Repositories/EfListingRepository.cs
Infrastructure/Persistence/Repositories/EfMemberRepository.cs
```

Delete `Infrastructure/InMemoryListingRepository.cs` and `Infrastructure/InMemoryMemberRepository.cs`.
One type per file. Classes are `public sealed`. Use file-scoped namespaces.

# DbContext

- `CampusMarketDbContext(DbContextOptions<CampusMarketDbContext> options)`.
- `DbSet<Listing> Listings`, `DbSet<Member> Members`. No DbSet and no repository for Reservation (it is part of the Listing aggregate).
- `OnModelCreating` only calls `ApplyConfigurationsFromAssembly`.

# Mapping rules (one IEntityTypeConfiguration<T> per entity)

The domain has private setters, get-only properties, private constructors and a private backing list, so everything is configured explicitly:

- Keys: `Listing.Id`, `Member.Id`, `Reservation.Id` use `ValueGeneratedNever()`. Without it EF treats a new Reservation added by `Listing.Reserve()` as an existing row and SaveChanges fails.
- Configure every property explicitly with `builder.Property(x => x.Prop)`, including get-only and private-set ones (Id, SellerId, CreatedAt, ExpiresAt, ListingId, BuyerId, Status, Version).
- Max lengths from the domain constants: `Listing.MaxTitleLength`, `Listing.MaxDescriptionLength`, `Member.MaxDisplayNameLength`, `Email.MaxLength`. Description is required (it is never null in the domain).
- Enums (`ListingCategory`, `ItemCondition`, `ListingStatus`, `ReservationStatus`) are stored as strings: `HasConversion<string>()`.
- `Listing.Version` is a concurrency token: `IsConcurrencyToken()`. The domain increments it, EF checks the old value.
- `Member.Email` (a record with private constructor): `HasConversion(e => e.Value, v => Email.Create(v))`, max length `Email.MaxLength`.
- `Listing.AskingPrice` (a `Money` record, private constructor): EF cannot bind a value object to the `Listing` constructor, so do NOT use `ComplexProperty` or `OwnsOne` (a previous run crashed at startup with the error "Cannot bind askingPrice in Listing"). Use a single-column `ValueConverter` directly: string "amount|currency" (amount with invariant culture), parsed back through `Money.Create`. Add a one-line code comment saying why. Do not change `Money` or `Listing`.
- `Listing.Reservations`: one-to-many to Reservation, foreign key `Reservation.ListingId`, `OnDelete(DeleteBehavior.Cascade)`, access through the private field: `Navigation(l => l.Reservations).HasField("_reservations").UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude()`.
- `Reservation` has no DbSet, so call `builder.ToTable("Reservations")` in `ReservationConfiguration` to keep table names plural like `Listings` and `Members`.
- Do not map static members (`Reservation.Lifetime`) or computed members.

# Repository rules

- Constructor takes `CampusMarketDbContext` (primary constructor). Implement the interface from `Domain/`, including the `CancellationToken cancellationToken = default` parameter on every method, and pass it to every EF call.
- `AddAsync`: `ArgumentNullException.ThrowIfNull`; if `AnyAsync` finds the Id, return `false`; otherwise Add, SaveChangesAsync, return `true`.
- `GetByIdAsync`: tracked query (handlers load, mutate, then call UpdateAsync).
- `GetAllAsync`: `AsNoTracking()`, `ToListAsync`, return as `IReadOnlyList<T>`.
- `UpdateAsync`: `ArgumentNullException.ThrowIfNull`; if the Id does not exist return `false`; the entity is expected to be tracked from `GetByIdAsync` in the same scope, so just SaveChangesAsync and return `true`. If the entity is `Detached`, throw `InvalidOperationException` with a clear message. Catch `DbUpdateConcurrencyException` and return `false` (known limitation: the endpoint maps `false` to 404; add a one-line comment saying so).
- `DeleteAsync`: load by Id; null returns `false`; Remove, SaveChangesAsync, return `true`. Same `DbUpdateConcurrencyException` rule as Update.
- No business logic in repositories.

# Wiring

- `PersistenceServiceCollectionExtensions.AddPersistence(this IServiceCollection services, string connectionString)`: `AddDbContext<CampusMarketDbContext>(o => o.UseSqlite(connectionString))`, then `AddScoped<IListingRepository, EfListingRepository>()` and `AddScoped<IMemberRepository, EfMemberRepository>()`. The lifetime MUST be Scoped (the DbContext is scoped).
- `Program.cs`: replace the two `AddSingleton` repository lines with `builder.Services.AddPersistence(builder.Configuration.GetConnectionString("Default") ?? "Data Source=campusmarket.db");`. After `builder.Build()`, create a scope and call `db.Database.EnsureCreated()` so the schema exists for any connection string (tests included). Fix the `using` lines. Change nothing else in Program.cs.
- `.gitignore`: add `*.db`, `*.db-shm`, `*.db-wal`.

# Definition of done (check all, report the results)

1. `dotnet build` succeeds with 0 warnings and 0 errors.
2. `git diff --stat` shows no changes under `Features/` or `Domain/`.
3. Smoke check with `dotnet run` and HTTP calls: create a member, create a listing, publish it, update it, get it by id (Status, Version and Price are correct), restart the app, get it again (data survived), delete it (204), get it again (404).
4. Remove anything created only for the smoke check.

# Example of expected output: Infrastructure/Persistence/Repositories/EfMemberRepository.cs

```csharp
using CampusMarket.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence.Repositories;

public sealed class EfMemberRepository(CampusMarketDbContext db) : IMemberRepository
{
&#x20;   public async Task<bool> AddAsync(Member member, CancellationToken cancellationToken = default)
&#x20;   {
&#x20;       ArgumentNullException.ThrowIfNull(member);

&#x20;       if (await db.Members.AnyAsync(m => m.Id == member.Id, cancellationToken))
&#x20;           return false;

&#x20;       db.Members.Add(member);
&#x20;       await db.SaveChangesAsync(cancellationToken);
&#x20;       return true;
&#x20;   }

&#x20;   public Task<Member?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
&#x20;       db.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

&#x20;   public async Task<IReadOnlyList<Member>> GetAllAsync(CancellationToken cancellationToken = default) =>
&#x20;       await db.Members.AsNoTracking().ToListAsync(cancellationToken);

&#x20;   public async Task<bool> UpdateAsync(Member member, CancellationToken cancellationToken = default)
&#x20;   {
&#x20;       ArgumentNullException.ThrowIfNull(member);

&#x20;       if (db.Entry(member).State == EntityState.Detached)
&#x20;           throw new InvalidOperationException("Member must be loaded through the repository before updating.");

&#x20;       if (!await db.Members.AnyAsync(m => m.Id == member.Id, cancellationToken))
&#x20;           return false;

&#x20;       await db.SaveChangesAsync(cancellationToken);
&#x20;       return true;
&#x20;   }

&#x20;   public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
&#x20;   {
&#x20;       var member = await db.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
&#x20;       if (member is null)
&#x20;           return false;

&#x20;       db.Members.Remove(member);
&#x20;       await db.SaveChangesAsync(cancellationToken);
&#x20;       return true;
&#x20;   }
}
```
