---
name: integration-testing
description: Writes HTTP integration tests for every CampusMarket vertical slice using WebApplicationFactory<Program> and a real in-memory SQLite database (one connection kept open per test, a fresh database per test). Every test sends a real HTTP request and asserts the status code, the response body and the database state. Use when asked to "add integration tests", "test the endpoints end to end", or to cover a slice under Features/ through HTTP. Never modifies Features/, Domain/ or Infrastructure/.
---

# Integration tests for CampusMarket

The API is an ASP.NET Core minimal API (`net10.0`, root namespace `CampusMarket`) with vertical slices
under `Features/<Area>/<UseCase>/`, hand-written CQRS handlers, and EF Core + SQLite persistence
(`CampusMarketDbContext`, registered by `AddPersistence` in `Program.cs`, schema created by
`EnsureCreated()` at startup). Your job is to add a test project that drives every slice through real
HTTP and checks the real database. Follow the rules below exactly.

## Scope and hard constraints

1. NEVER modify anything under `Features/`, `Domain/` or `Infrastructure/`, and do not change `Program.cs`.
   If a test reveals a bug, keep the test asserting the **correct** behaviour, let it fail, and report it.
2. The only change outside the test project is one line in `CampusMarket.csproj` (see "Project setup").
3. Tests run through `WebApplicationFactory<Program>`. Do not add `public partial class Program`:
   the .NET 10 Web SDK already generates a public `Program`.
4. No mocks of handlers or repositories, no EF Core InMemory provider, no file-based database.
   The only replaced services are the `DbContext` options (→ in-memory SQLite) and `TimeProvider`
   (→ `FakeTimeProvider`).
5. No `Thread.Sleep`, no `Task.Delay`, no `DateTime.Now`/`UtcNow`. Time comes from `Factory.Clock`.

## Project setup

```
tests/CampusMarket.IntegrationTests/
    CampusMarket.IntegrationTests.csproj
    CampusMarketApiFactory.cs
    IntegrationTestBase.cs
    Members/<UseCase>Tests.cs      // one class per Members slice
    Listings/<UseCase>Tests.cs     // one class per Listings slice
```

Create it with:
```
dotnet new xunit -n CampusMarket.IntegrationTests -o tests/CampusMarket.IntegrationTests
dotnet add tests/CampusMarket.IntegrationTests reference CampusMarket.csproj
dotnet add tests/CampusMarket.IntegrationTests package Microsoft.AspNetCore.Mvc.Testing --version "10.0.*"
dotnet add tests/CampusMarket.IntegrationTests package Microsoft.Extensions.TimeProvider.Testing
```
Delete the generated `UnitTest1.cs`. Keep the template's xUnit v2 packages; add no other packages.

`CampusMarket.csproj` sits at the repository root, so by default it would compile `tests/**/*.cs` too.
Add exactly this line to its first `<PropertyGroup>`:
```xml
<DefaultItemExcludes>$(DefaultItemExcludes);tests/**</DefaultItemExcludes>
```

Namespaces follow folders: `CampusMarket.IntegrationTests`, `CampusMarket.IntegrationTests.Listings`, ...

## The factory (copy exactly)

`CampusMarketApiFactory.cs`
```csharp
using CampusMarket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CampusMarket.IntegrationTests;

public sealed class CampusMarketApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<CampusMarketDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<CampusMarketDbContext>>();
            services.AddDbContext<CampusMarketDbContext>(options => options.UseSqlite(_connection));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}
```

`Program.cs` already calls `EnsureCreated()` at startup, so the schema is created on this connection
when the first client is created. Do not call `EnsureCreated()` again in tests.

## The test base (copy exactly)

`IntegrationTestBase.cs`
```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CampusMarket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMarket.IntegrationTests;

public abstract class IntegrationTestBase : IDisposable
{
    protected static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    protected IntegrationTestBase()
    {
        Factory = new CampusMarketApiFactory();
        Client = Factory.CreateClient();
    }

    protected CampusMarketApiFactory Factory { get; }
    protected HttpClient Client { get; }

    protected async Task SeedAsync(params object[] entities)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusMarketDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    protected async Task<T> QueryDbAsync<T>(Func<CampusMarketDbContext, Task<T>> query)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusMarketDbContext>();
        return await query(db);
    }

    protected static async Task<T> ReadBodyAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static async Task AssertProblemAsync(
        HttpResponseMessage response, HttpStatusCode status, string title, string detail)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await ReadBodyAsync<ProblemDetails>(response);
        Assert.Equal((int)status, problem.Status);
        Assert.Equal(title, problem.Title);
        Assert.Equal(detail, problem.Detail);
    }

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
```

xUnit creates a new test-class instance for every test, so every test gets its own factory, connection
and empty database. Never share the factory through `IClassFixture` or `ICollectionFixture`, and never
make it `static`: that would share one database between tests.

## Test rules

1. **Naming:** test class `<UseCase>Tests` (`sealed`, inherits `IntegrationTestBase`); test method
   `Given_<State>_When_<Action>_Then_<Outcome>`, each part PascalCase without extra underscores, e.g.
   `Given_DraftListing_When_Publishing_Then_Returns200AndListingIsActive`. Every test is `public async Task`
   with `[Fact]` and has `// Given`, `// When`, `// Then` comments.
2. **Given** seeds data directly with `SeedAsync`, built only through domain factories and methods
   (`Member.Create`, `Email.Create`, `Listing.Create`, `Money.Create`, `listing.Publish()`,
   `listing.Reserve(buyerId, 0, Factory.Clock.GetUtcNow())`). Use `Factory.Clock.GetUtcNow()` for every
   timestamp. Never seed through the API.
3. **When** is exactly one HTTP call with `Client`, to the literal versioned route (`/api/v1/...`).
   Send bodies with `PostAsJsonAsync`/`PutAsJsonAsync(url, request, Json)` using the slice's existing
   `*Request` record. Read bodies with `ReadBodyAsync<T>` using the slice's existing `*Response` record.
4. **Then** asserts all three, in this order:
   - **Status code:** `Assert.Equal(HttpStatusCode.X, response.StatusCode)`. For 201 also assert
     `response.Headers.Location!.OriginalString == "/api/v1/<area>/{id}"`.
   - **Body:** every field of the response record that the test controls or that the slice computes
     (Id, values sent, `Status`, `Version`, `Price`/`Currency`, `CreatedAt == Factory.Clock.GetUtcNow()`,
     paging fields). For 204 assert the body is empty (`Assert.Empty(await response.Content.ReadAsByteArrayAsync())`).
     For failures call `AssertProblemAsync` with the exact title and detail from the table below. Do not
     assert the `Content-Type`: these endpoints return `ProblemDetails` as `application/json`.
   - **Database:** read with `QueryDbAsync` (it uses a fresh `DbContext`, so nothing is served from the
     request's change tracker). On success assert the persisted values; on failure assert nothing changed
     (row counts, and the seeded entity's fields and `Version`). Read-only slices assert the database still
     holds exactly what was seeded.
5. Status, versions and enum values come from the domain: a new listing is `Draft` with `Version` 1; every
   `Update`, `Publish` and `Reserve` adds 1. The default currency is `"RON"`. Emails are stored trimmed and
   lower-cased. Use real enum members (`ListingCategory.Textbook`, `ItemCondition.Good`, ...).
6. When order matters (list endpoints sort by `CreatedAt`, then `Id`), call `Factory.Clock.Advance(TimeSpan.FromMinutes(1))`
   between seeded entities. Never rely on `Guid` order.
7. No shared mutable state, no test ordering, no `try/catch` in tests.

## Required coverage (at least these 22 tests)

At least one happy path and the listed failure per slice. You may add more cases.

| Slice          | Request                                  | Happy path                                    | Required failure (status, title, detail) |
|----------------|------------------------------------------|-----------------------------------------------|------------------------------------------|
| CreateMember   | `POST /api/v1/members`                   | 201 + Location; member stored                 | email `"not-an-email"` → 400, `Bad request`, `Email is not a valid address.`; no member stored |
| UpdateMember   | `PUT /api/v1/members/{id}`               | 200; new name and email stored                | display name `"   "` (valid email) → 400, `Bad request`, `DisplayName is required.`; old values kept |
| DeleteMember   | `DELETE /api/v1/members/{id}`            | 204; member gone                              | member owns a listing → 409, `Conflict`, `A member who still has listings cannot be deleted. Delete their listings first.`; member and listing kept |
| GetMemberById  | `GET /api/v1/members/{id}`               | 200 with seeded values                        | unknown id → 404, `Not found`, `Member {id} was not found.` |
| GetMembers     | `GET /api/v1/members?search=&page=&pageSize=` | 200; `search` filters, `TotalCount` correct | `page=0` → 400, `Bad request`, `page must be 1 or greater.` |
| CreateListing  | `POST /api/v1/listings`                  | 201 + Location; `Draft`, `Version` 1 stored   | unknown seller id → 400, `Bad request`, `Seller {id} does not exist.`; no listing stored |
| UpdateListing  | `PUT /api/v1/listings/{id}`              | 200; new values stored, `Version` 2           | price `0` → 400, `Bad request`, `Price must be greater than zero.`; old values and `Version` 1 kept |
| PublishListing | `POST /api/v1/listings/{id}/publish`     | 200; `Active`, `Version` 2 stored             | listing already published → 409, `Conflict`, `Only a draft listing can be published (current status: Active).`; still `Active`, `Version` 2 |
| DeleteListing  | `DELETE /api/v1/listings/{id}`           | 204; listing gone                             | reserved listing → 409, `Conflict`, `A Reserved listing cannot be deleted.`; listing still `Reserved` with its one reservation, `Version` 3 |
| GetListingById | `GET /api/v1/listings/{id}`              | 200 with seeded values and `Reservations`     | unknown id → 404, `Not found`, `Listing {id} was not found.` |
| GetListings    | `GET /api/v1/listings?category=&minPrice=&maxPrice=&page=&pageSize=` | 200; `category` filters, `TotalCount` correct | `minPrice=100&maxPrice=10` → 400, `Bad request`, `minPrice cannot be greater than maxPrice.` |

`{id}` in a detail is the id used in the request, formatted with the default `Guid` format
(`$"Listing {id} was not found."`).

## Full example: PublishListing

`Listings/PublishListingTests.cs`
```csharp
using System.Net;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.PublishListing;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class PublishListingTests : IntegrationTestBase
{
    [Fact]
    public async Task Given_DraftListing_When_Publishing_Then_Returns200AndListingIsActive()
    {
        var listing = NewListing();
        await SeedAsync(listing);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/publish", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadBodyAsync<PublishListingResponse>(response);
        Assert.Equal(listing.Id, body.Id);
        Assert.Equal(ListingStatus.Active, body.Status);
        Assert.Equal(2, body.Version);

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(2, saved.Version);
    }

    [Fact]
    public async Task Given_PublishedListing_When_Publishing_Then_Returns409AndListingIsUnchanged()
    {
        var listing = NewListing();
        listing.Publish();
        await SeedAsync(listing);

        var response = await Client.PostAsync($"/api/v1/listings/{listing.Id}/publish", null);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Conflict",
            "Only a draft listing can be published (current status: Active).");

        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(2, saved.Version);
    }

    private Listing NewListing() => Listing.Create(
        Guid.NewGuid(), "Calculus I", "Barely used", ListingCategory.Textbook, ItemCondition.Good,
        Money.Create(45m), Factory.Clock.GetUtcNow());
}
```

A listing does not need its seller to exist in the database (there is no foreign key to `Members`),
so seed a seller only for slices that check it (`CreateListing`, `DeleteMember`).

## Before you finish, check every item

1. `dotnet build` at the repository root succeeds with 0 warnings and 0 errors (proves `tests/**` is excluded).
2. `dotnet test tests/CampusMarket.IntegrationTests` passes. Run it twice; both runs pass (no shared state).
3. `git status` shows no changes under `Features/`, `Domain/`, `Infrastructure/` or to `Program.cs`, and the
   only change to `CampusMarket.csproj` is the `DefaultItemExcludes` line.
4. There is one `<UseCase>Tests` class for each of the 11 slices, each with at least one success test and
   the failure from the table (22 tests minimum).
5. Every test method matches `^Given_[A-Za-z0-9]+_When_[A-Za-z0-9]+_Then_[A-Za-z0-9]+$`.
6. Every test asserts the status code, the body (or empty body for 204) and the database through `QueryDbAsync`.
7. `grep -rnE "IClassFixture|ICollectionFixture|Task.Delay|Thread.Sleep|DateTime(Offset)?\.(Utc)?Now|UseInMemoryDatabase" tests`
   returns nothing.
8. No `campusmarket.db` file was created or modified by the test run.

Finally, report the files created and changed, the number of tests per slice, and any test that fails
because of a bug in the API (with the expected and actual result).
