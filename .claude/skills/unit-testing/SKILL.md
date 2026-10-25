---
name: unit-testing
description: Generates the xUnit + FluentAssertions 7 unit-test project for CampusMarket (tests/CampusMarket.UnitTests) covering 100% of Domain/ and every CQRS handler under Features/, using hand-written fakes (repositories and a fake TimeProvider clock, no mocking library), Given_When_Then names and Arrange-Act-Assert. Also wires coverlet + ReportGenerator so coverage is measured and enforced, and documents every coverage exclusion. Use when asked to "write unit tests", "add tests for the domain/handlers", "reach 100% coverage" or "generate the coverage report". Does not test endpoints or EF repositories (those belong to integration tests) and never changes production code.
---

# Unit testing for CampusMarket

You are adding a unit-test project to an existing ASP.NET Core minimal API (`net10.0`, root namespace
`CampusMarket`). `CampusMarket.csproj` sits at the **repository root**. The code is organized as vertical
slices with hand-written CQRS (see the `cqrs` skill) and EF Core + SQLite repositories (see the
`efcore-sqlite-repositories` skill). Follow every rule below exactly.

## The codebase you are testing (read it before writing anything)

- `Domain/` holds the business rules. Objects are built through static factories, never `new`:
  `Listing.Create(sellerId, title, description, category, condition, askingPrice, createdAt, id?)`,
  `Money.Create(amount, currency = "RON")`, `Member.Create(displayName, email, createdAt, id?)`,
  `Email.Create(value)`. Invariant violations throw `DomainException` with a fixed message.
- `Listing` state machine: `Draft --Publish--> Active --Reserve--> Reserved --ConfirmSale--> Sold`,
  `Reserved --CancelReservation or 48h expiry--> Active`. Every change increments `Version`.
  `Reserve`, `CancelReservation` and `ConfirmSale` take `DateTimeOffset now` and first release an expired
  reservation (`Reservation.Lifetime` = 48h, `IsActiveAt(now)` is `now < ExpiresAt`).
- `Guard`, `Reservation.Create`, `Cancel`, `Confirm` and `Expire` are **internal**. Test them only
  through the public API of `Listing`. Do **not** add `InternalsVisibleTo`.
- `Features/Common/`: `Result`, `Result<T>`, `Error`/`ErrorType` (`Validation`, `NotFound`, `Conflict`),
  `Paging`, `ICommandHandler<>`, `IQueryHandler<,>`.
- Handlers (`Features/<Area>/<UseCase>/<UseCase>Handler.cs`) take repository interfaces
  (`IListingRepository`, `IMemberRepository`) and sometimes `TimeProvider` through their primary
  constructor, and expose `HandleAsync(commandOrQuery, CancellationToken)` returning `Result`/`Result<T>`.
  They never throw for expected failures.

Read every file under `Domain/` and every `*Handler.cs`, `*Command.cs`, `*Query.cs`, `*Response.cs`,
`ListingSummary.cs` and `MemberSummary.cs` before writing a test. Copy error messages from the source,
never from memory.

## Hard constraints

1. **Never modify production code**: nothing under `Domain/`, `Features/`, `Infrastructure/`, nor
   `Program.cs`. The only production file you may touch is `CampusMarket.csproj`, and only to add the
   `tests/**` exclusion below. If a test shows a bug or something cannot be covered without changing
   production code, STOP and report it. Do not "fix" it and do not weaken the test.
2. Never use `[ExcludeFromCodeCoverage]`, `#if`, or a coverage filter to hide code that can be unit-tested.
3. No mocking library: **no Moq, NSubstitute, FakeItEasy, JustMock, AutoFixture**. Also no
   `Microsoft.Extensions.TimeProvider.Testing`. Every test double is hand-written.
4. FluentAssertions is pinned to **`7.*`** (Apache 2.0). Never 8.x (commercial license).
5. Do not write endpoint tests, `WebApplicationFactory` tests or EF/SQLite tests. Those are integration tests.
6. Do not edit `PROMPTS.md` (the user logs runs with `/log`).

## Project setup

Run from the repository root:

```bash
dotnet new xunit -o tests/CampusMarket.UnitTests -n CampusMarket.UnitTests --framework net10.0
dotnet add tests/CampusMarket.UnitTests reference CampusMarket.csproj
dotnet add tests/CampusMarket.UnitTests package FluentAssertions --version "7.*"
dotnet add tests/CampusMarket.UnitTests package coverlet.msbuild --version "6.*"
dotnet remove tests/CampusMarket.UnitTests package coverlet.collector
dotnet new tool-manifest            # skip if .config/dotnet-tools.json already exists
dotnet tool install dotnet-reportgenerator-globaltool
```

Delete the template's `UnitTest1.cs`. Keep the template's `xunit`, `xunit.runner.visualstudio` and
`Microsoft.NET.Test.Sdk` references (xUnit **v2**; do not switch to `xunit.v3`).

Because the web project is at the root, its default globs would compile the test files. Add exactly this
to `CampusMarket.csproj` and change nothing else in it:

```xml
<ItemGroup>
  <Compile Remove="tests/**" />
  <Content Remove="tests/**" />
  <None Remove="tests/**" />
  <EmbeddedResource Remove="tests/**" />
</ItemGroup>
```

Do not create a `.sln`/`.slnx` in the root (it would make `dotnet build` at the root ambiguous).

The final `tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj` must look like this (versions as
resolved by `dotnet add`, FluentAssertions literally `7.*`):

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <RootNamespace>CampusMarket.UnitTests</RootNamespace>
  </PropertyGroup>

  <!-- Coverage: measured on every `dotnet test`, build fails below 100% line and method coverage. -->
  <PropertyGroup>
    <CollectCoverage>true</CollectCoverage>
    <CoverletOutputFormat>cobertura</CoverletOutputFormat>
    <CoverletOutput>$(MSBuildThisFileDirectory)../../coverage/</CoverletOutput>
    <Include>[CampusMarket]CampusMarket.Domain.*,[CampusMarket]CampusMarket.Features.*</Include>
    <Exclude>[CampusMarket]CampusMarket.Features.*Endpoint*,[CampusMarket]CampusMarket.Features.Common.ApiProblems</Exclude>
    <ExcludeByFile>**/Program.cs</ExcludeByFile>
    <Threshold>100</Threshold>
    <ThresholdType>line,method</ThresholdType>
    <ThresholdStat>total</ThresholdStat>
  </PropertyGroup>

  <ItemGroup>
    <!-- template packages: Microsoft.NET.Test.Sdk, xunit, xunit.runner.visualstudio -->
    <PackageReference Include="FluentAssertions" Version="7.*" />
    <PackageReference Include="coverlet.msbuild" Version="6.*">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
    </PackageReference>
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\CampusMarket.csproj" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
    <Using Include="FluentAssertions" />
  </ItemGroup>

</Project>
```

The `Include` filter limits measurement to `Domain` and `Features`. `Infrastructure` and `Program` are
therefore not measured; the `Exclude` removes the HTTP-only types. Every one of these must be listed in
`COVERAGE.md` (see below).

## Folder layout: tests mirror production

Namespace = `CampusMarket.UnitTests.` + folder path. One test class per production class, in the folder
that mirrors the production file.

```
tests/CampusMarket.UnitTests/
    CampusMarket.UnitTests.csproj
    TestDoubles/
        FakeClock.cs
        FakeListingRepository.cs
        FakeMemberRepository.cs
    TestData/
        Build.cs                         // factory helpers for valid domain objects
    Domain/
        Listings/ListingTests.cs
        Listings/MoneyTests.cs
        Members/MemberTests.cs
        Members/EmailTests.cs
        Reservations/ReservationTests.cs
    Features/
        Common/ResultTests.cs
        Common/ErrorTests.cs
        Common/PagingTests.cs
        Listings/CreateListing/CreateListingHandlerTests.cs
        Listings/UpdateListing/UpdateListingHandlerTests.cs
        Listings/PublishListing/PublishListingHandlerTests.cs
        Listings/DeleteListing/DeleteListingHandlerTests.cs
        Listings/GetListingById/GetListingByIdHandlerTests.cs
        Listings/GetListings/GetListingsHandlerTests.cs
        Members/CreateMember/CreateMemberHandlerTests.cs
        Members/UpdateMember/UpdateMemberHandlerTests.cs
        Members/DeleteMember/DeleteMemberHandlerTests.cs
        Members/GetMemberById/GetMemberByIdHandlerTests.cs
        Members/GetMembers/GetMembersHandlerTests.cs
```

If the production code has a handler or domain class that is not in this list, add the mirrored test class
for it too. Do not create test classes for endpoints, `*Endpoints`, `ApiProblems` or `Infrastructure`.

## Naming

- Test class: `<ClassUnderTest>Tests`, `public sealed class`. Examples: `ListingTests`, `MoneyTests`,
  `PublishListingHandlerTests`, `PagingTests`.
- Test method: `Given_<state>_When_<action>_Then_<expected>`, PascalCase inside each part, no other
  underscores. Async tests return `async Task`. Examples:
  - `Given_DraftListing_When_Publishing_Then_StatusIsActive`
  - `Given_ExpiredReservation_When_ConfirmingSale_Then_ThrowsDomainException`
  - `Given_MissingListing_When_Publishing_Then_ReturnsNotFound`
  - `Given_ReservationOlderThan48Hours_When_Reserving_Then_PreviousReservationIsExpired`
- The object under test is a field or local named after its role: `_handler`, `listing`, `money`.
  Never `sut`. Fakes are fields named after the dependency: `_listings`, `_members`, `_clock`.

## Rules every test follows

1. **Arrange-Act-Assert** with exactly one blank line between the three blocks and no `// Arrange`
   comments. If there is nothing to arrange, the test has two blocks (Act, Assert). For exceptions, the
   Act block is `var act = () => ...;` and the Assert block is `act.Should().Throw<DomainException>()...`.
2. **One behavior per test.** Several assertions are fine only when they describe that one behavior (for
   example the fields of one response). A success test and a failure test are always separate.
3. **No logic in tests**: no `if`, `else`, `switch`, `?:`, `for`, `foreach`, `while`, LINQ queries that
   compute expected values, or `try/catch`. Expected values are literals or constants. Logic is allowed
   only inside `TestDoubles/` and `TestData/`.
4. **`[Theory]` for input variants** of the same behavior (blank strings, invalid currencies, out-of-range
   paging). `decimal` cannot be an attribute argument: use `public static TheoryData<decimal> X => new() { 0m, -1m };`
   with `[MemberData(nameof(X))]`. For `null`/empty/whitespace strings use `[InlineData(null)]`,
   `[InlineData("")]`, `[InlineData("   ")]` with a `string?` parameter.
5. **Hand-written fakes only**, from `TestDoubles/`. Use the **real domain objects** (never fake a
   `Listing` or `Member`).
6. **Fake clock, never real time**: no `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now`,
   `DateTimeOffset.UtcNow` or `TimeProvider.System` anywhere in the test project. Handlers get a
   `FakeClock`; domain methods get `Build.Now` or `Build.Now + TimeSpan...`.
7. **Independent of order**: every test builds its own state. Fakes and handlers are instance fields
   created in the constructor (xUnit creates a new class instance per test). No `static` mutable state,
   no `IClassFixture`/`ICollectionFixture` with mutable state, no test reading data another test wrote.
8. **Assert behavior, not implementation**: assert on the returned `Result` (`IsSuccess`, `Error.Type`,
   `Error.Message`, `Value`), on the domain object's public state, and on what the fake repository
   **stores**. Never assert how many times a method was called or in which order, never use reflection
   or private members. The only exception: query handler tests assert `WriteCount == 0` once per query
   handler, because "queries never change state" is part of the contract.
9. Assert error messages exactly as written in the production code (`.WithMessage("...")` for exceptions,
   `.Be("...")` for `Error.Message`). Use the real values: for example
   `$"Listing {id} was not found."` with the id from the test.
10. Pass `CancellationToken.None` to `HandleAsync`.
11. FluentAssertions only (`.Should()`); no `Assert.*` from xUnit.

## Test doubles (write exactly these)

`TestDoubles/FakeClock.cs`
```csharp
namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeClock(DateTimeOffset now) : TimeProvider
{
    private DateTimeOffset _now = now;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}
```

`TestDoubles/FakeListingRepository.cs` (write `FakeMemberRepository` the same way for `Member`)
```csharp
using CampusMarket.Domain.Listings;

namespace CampusMarket.UnitTests.TestDoubles;

public sealed class FakeListingRepository : IListingRepository
{
    private readonly Dictionary<Guid, Listing> _items = [];

    // Switches to simulate the repository refusing a write (duplicate id, row deleted concurrently).
    public bool AddSucceeds { get; set; } = true;
    public bool UpdateSucceeds { get; set; } = true;
    public bool DeleteSucceeds { get; set; } = true;

    public int WriteCount { get; private set; }

    public IReadOnlyCollection<Listing> Stored => _items.Values;

    public void Seed(params Listing[] listings)
    {
        foreach (var listing in listings)
            _items[listing.Id] = listing;
    }

    public Task<bool> AddAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        return Task.FromResult(AddSucceeds && _items.TryAdd(listing.Id, listing));
    }

    public Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));

    public Task<IReadOnlyList<Listing>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Listing>>(_items.Values.ToList());

    public Task<bool> UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        return Task.FromResult(UpdateSucceeds && _items.ContainsKey(listing.Id));
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        WriteCount++;
        return Task.FromResult(DeleteSucceeds && _items.Remove(id));
    }
}
```

`TestData/Build.cs`: factory helpers that return **valid** domain objects in a given state, so tests stay
short. All times derive from one fixed instant.
```csharp
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;

namespace CampusMarket.UnitTests.TestData;

public static class Build
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    public static Member NewMember(string displayName = "Ana Pop", string email = "ana@campus.ro", DateTimeOffset? createdAt = null) =>
        Member.Create(displayName, Email.Create(email), createdAt ?? Now);

    public static Listing DraftListing(
        Guid? sellerId = null,
        decimal price = 100m,
        ListingCategory category = ListingCategory.Textbook,
        DateTimeOffset? createdAt = null) =>
        Listing.Create(sellerId ?? Guid.NewGuid(), "Calculus I", "Barely used", category,
            ItemCondition.Good, Money.Create(price), createdAt ?? Now);

    public static Listing ActiveListing(Guid? sellerId = null)
    {
        var listing = DraftListing(sellerId);
        listing.Publish();
        return listing;
    }

    public static Listing ReservedListing(Guid buyerId, DateTimeOffset? reservedAt = null, Guid? sellerId = null)
    {
        var listing = ActiveListing(sellerId);
        listing.Reserve(buyerId, 0, reservedAt ?? Now);
        return listing;
    }

    public static Listing SoldListing(Guid? sellerId = null)
    {
        var seller = sellerId ?? Guid.NewGuid();
        var listing = ReservedListing(Guid.NewGuid(), Now, seller);
        listing.ConfirmSale(seller, Now);
        return listing;
    }
}
```
Helper names never equal a type name (`NewMember`, not `Member`). Never write a partially qualified
`Domain.X` or `Features.X` inside the test project: it resolves to `CampusMarket.UnitTests.Domain` /
`CampusMarket.UnitTests.Features` and fails to compile. Use `using` directives with full names
(`using CampusMarket.Domain.Listings;`) at the top of the file. Tests import `using CampusMarket.UnitTests.TestData;`.

## Example: domain test

```csharp
using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.UnitTests.TestData;

namespace CampusMarket.UnitTests.Domain.Listings;

public sealed class ListingTests
{
    [Fact]
    public void Given_DraftListing_When_Publishing_Then_StatusIsActiveAndVersionIncrements()
    {
        var listing = Build.DraftListing();

        listing.Publish();

        listing.Status.Should().Be(ListingStatus.Active);
        listing.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ExpiredReservation_When_ConfirmingSale_Then_ThrowsDomainException()
    {
        var sellerId = Guid.NewGuid();
        var listing = Build.ReservedListing(Guid.NewGuid(), Build.Now, sellerId);

        var act = () => listing.ConfirmSale(sellerId, Build.Now + Reservation.Lifetime);

        act.Should().Throw<DomainException>()
            .WithMessage("Only a reserved listing can be sold (current status: Active).");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankTitle_When_Creating_Then_ThrowsDomainException(string? title)
    {
        var act = () => Listing.Create(Guid.NewGuid(), title, "desc", ListingCategory.Laptop,
            ItemCondition.New, Money.Create(10m), Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Title is required.");
    }
}
```

## Example: handler test

```csharp
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Common;
using CampusMarket.Features.Listings.PublishListing;
using CampusMarket.UnitTests.TestData;
using CampusMarket.UnitTests.TestDoubles;

namespace CampusMarket.UnitTests.Features.Listings.PublishListing;

public sealed class PublishListingHandlerTests
{
    private readonly FakeListingRepository _listings = new();
    private readonly PublishListingHandler _handler;

    public PublishListingHandlerTests() => _handler = new PublishListingHandler(_listings);

    [Fact]
    public async Task Given_DraftListing_When_Publishing_Then_ReturnsActiveListing()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new PublishListingCommand(listing.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new PublishListingResponse(listing.Id, ListingStatus.Active, 2));
        _listings.Stored.Single().Status.Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_ActiveListing_When_Publishing_Then_ReturnsConflict()
    {
        var listing = Build.ActiveListing();
        _listings.Seed(listing);

        var result = await _handler.HandleAsync(new PublishListingCommand(listing.Id), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("Only a draft listing can be published (current status: Active).");
    }

    [Fact]
    public async Task Given_MissingListing_When_Publishing_Then_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        var result = await _handler.HandleAsync(new PublishListingCommand(id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Be($"Listing {id} was not found.");
    }

    [Fact]
    public async Task Given_ListingDeletedConcurrently_When_Publishing_Then_ReturnsNotFound()
    {
        var listing = Build.DraftListing();
        _listings.Seed(listing);
        _listings.UpdateSucceeds = false;

        var result = await _handler.HandleAsync(new PublishListingCommand(listing.Id), CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }
}
```

Handlers that need time are built with `new FakeClock(Build.Now)`, and the test asserts that
`CreatedAt` equals `Build.Now` (proving the handler reads the injected clock).

## Required scenarios (minimum; add more until coverage is 100%)

Domain:
- `MoneyTests`: rounds to 2 decimals away from zero (`12.345m` → `12.35m`) and trims/uppercases currency
  (`" eur "` → `"EUR"`); default currency is `"RON"`; zero amount is allowed; negative amount throws;
  `[Theory]` invalid currency (`null`, `""`, `"EU"`, `"EURO"`, `"R0N"`) throws.
- `EmailTests`: trims and lowercases; `[Theory]` missing (`null`, `""`, `"   "`) → `"Email is required."`;
  longer than `Email.MaxLength` throws; `[Theory]` invalid (`"not-an-email"`, `"Ana <ana@campus.ro>"`,
  `"ana@localhost"`) → `"Email is not a valid address."`; `ToString()` returns `Value`.
- `MemberTests`: `Create` trims the name and keeps the given id and `createdAt`; `Create` without id
  generates a non-empty id; empty-GUID id throws; blank / too-long name throws; null email throws;
  `Update` changes name and email; invalid `Update` leaves the member unchanged; `EnsureCanBeRemoved`
  throws when one listing has `SellerId == member.Id` and does not throw for other sellers' listings or
  for an empty list.
- `ListingTests`: `Create` (Draft, `Version` 1, trimmed title, null description becomes `""`, given or
  generated id); every `Create` guard (empty id, empty seller, blank/too-long title, too-long description,
  undefined `(ListingCategory)99` and `(ItemCondition)99`, null price → `"Price is required."`, zero price →
  `"Price must be greater than zero."`); `Update` on Draft and Active; `Update` on Reserved and Sold throws
  and on invalid input leaves the listing unchanged; `Publish` from Draft and from non-Draft; `Reserve`
  (sets Reserved, reservation `ExpiresAt == now + 48h`), empty buyer, seller reserving own listing,
  Draft/Reserved/Sold messages, `buyerActiveReservations` = 2 succeeds and = 3 throws, still reserved at
  47h59m, expired at exactly 48h so a new buyer can reserve and the old reservation is `Expired`;
  `CancelReservation` (Active again, reservation `Cancelled`), unknown id, already cancelled, expired;
  `ConfirmSale` (Sold, reservation `Confirmed`), wrong seller, not reserved, expired reservation;
  `EnsureCanBeDeleted` succeeds for Draft and Active and throws for Reserved and Sold.
- `ReservationTests` (through `Listing.Reserve`): `IsActiveAt` is true just before `ExpiresAt`, false at
  `ExpiresAt`, false after the reservation is cancelled.

Features/Common:
- `ResultTests`: `Success()` / `Failure()` (generic and non-generic), implicit conversions from value and
  from `Error`, `Value` on a failed `Result<T>` throws `InvalidOperationException`.
- `ErrorTests`: each factory sets the right `ErrorType` and message.
- `PagingTests`: `[Theory]` invalid page/pageSize returns the exact message; valid returns null;
  `Skip` for normal values and the overflow clamp (`Skip(int.MaxValue, 100)` → `int.MaxValue`).

Handlers, one test class each. Cover **every row of the status table in the `cqrs` skill**:
- Success: assert the full response (`.Should().Be(new XResponse(...))` or `BeEquivalentTo`) and what the
  fake now stores.
- Each failure: assert `Error.Type` and exact `Error.Message`, and that the stored data did not change.
- Repository refusal paths via `AddSucceeds` / `UpdateSucceeds` / `DeleteSucceeds = false`.
- `CreateListing` / `UpdateListing`: null `Currency` uses `"RON"`; invalid currency → Validation;
  missing seller → Validation `$"Seller {id} does not exist."`.
- `DeleteMember`: member with a listing → Conflict, and the member is still stored.
- `GetListings`: filter by category, by min price, by max price (inclusive bounds), no filters returns all,
  results ordered by `CreatedAt` then `Id`, page 2 returns the right slice and the full `TotalCount`,
  `[Theory]` invalid paging → Validation, `minPrice > maxPrice` → Validation, and `WriteCount` stays 0.
- `GetMembers`: search is trimmed and case-insensitive, blank search returns all, ordering, paging,
  invalid paging → Validation, and `WriteCount` stays 0.
- `GetListingById` (including mapped reservations) and `GetMemberById`: found and not found.

## Coverage report and exclusions

1. Run `dotnet test tests/CampusMarket.UnitTests`. It writes `coverage/coverage.cobertura.xml` and fails
   if line or method coverage of the measured code is below 100%.
2. Generate the report:
   ```bash
   dotnet tool restore
   dotnet tool run reportgenerator -reports:coverage/coverage.cobertura.xml -targetdir:coverage/report "-reporttypes:Html;MarkdownSummaryGithub"
   ```
   Commit `coverage/` (it is part of the delivery) and `.config/dotnet-tools.json`. Do not add `coverage/`
   to `.gitignore`.
3. Read `coverage/report/SummaryGithub.md`. Line and method coverage must be 100% for every class. Aim for
   100% branch coverage too; any branch you cannot reach through the public API must be listed in
   `COVERAGE.md` with the reason (for example, in `Listing.ReleaseExpiredReservation` the `active is null`
   case is unreachable because a `Reserved` listing always has an active reservation). Never list a branch
   just because writing the test is inconvenient.
4. Create `COVERAGE.md` at the repository root:

```markdown
# Coverage

Measured with coverlet.msbuild on `CampusMarket.Domain.*` and `CampusMarket.Features.*` by the unit tests.
Result: <line>% line, <branch>% branch, <method>% method (from coverage/report/SummaryGithub.md).
HTML report: coverage/report/index.html

## Exclusions

| Excluded | Justification |
|----------|---------------|
| `Program.cs` | Host startup and DI wiring; it only runs inside a real host (integration tests). |
| `CampusMarket.Infrastructure.*` | EF Core + SQLite repositories need a real database; covered by the integration tests. |
| `Features/**/*Endpoint.cs`, `Features/*/*Endpoints.cs` | HTTP mapping and route/DI registration; covered by the integration tests. |
| `Features/Common/ApiProblems.cs` | Builds ASP.NET Core `ProblemDetails` HTTP results; covered by the integration tests. |
| Compiler-generated code (record `Equals`/`GetHashCode`/`ToString`, async state machines' hidden lines) | Generated by the compiler, not written by us; coverlet does not instrument it. |

## Unreachable branches

| File:Line | Branch | Why it cannot be reached |
|-----------|--------|--------------------------|
```
Fill the result line with the real numbers, and the last table with the real file and line (or write
"None." if there are none).

5. Add this section to `README.md` (exactly 5 lines under the heading; if the section already exists,
   update it instead of adding a second one):

```markdown
## Tests and coverage

1. Install the .NET 10 SDK, then run `dotnet tool restore` once in the repository root.
2. Unit tests: `dotnet test tests/CampusMarket.UnitTests` (fails if Domain + handler coverage drops below 100%).
3. Raw coverage is written to `coverage/coverage.cobertura.xml`.
4. HTML report: `dotnet tool run reportgenerator -reports:coverage/coverage.cobertura.xml -targetdir:coverage/report "-reporttypes:Html;MarkdownSummaryGithub"`.
5. Open `coverage/report/index.html`; every exclusion is justified in `COVERAGE.md`.
```

## Before you finish, check every item

Run these from the repository root and fix any failure (in the tests, never in production code):

1. `dotnet build CampusMarket.csproj` and `dotnet test tests/CampusMarket.UnitTests` succeed with
   0 warnings, all tests green, and the coverlet threshold passes (line and method 100%).
2. Run `dotnet test tests/CampusMarket.UnitTests` a second time: same result (no order or time dependence).
3. `git status` shows no change under `Domain/`, `Features/`, `Infrastructure/` or in `Program.cs`, and
   the only change in `CampusMarket.csproj` is the `tests/**` `ItemGroup`.
4. No mocking library and FluentAssertions on 7.x:
   `grep -nE "Moq|NSubstitute|FakeItEasy|AutoFixture|TimeProvider.Testing" tests/CampusMarket.UnitTests/*.csproj` returns nothing, and
   `grep -n "FluentAssertions" tests/CampusMarket.UnitTests/*.csproj` shows `Version="7.*"`.
5. No real time: `grep -rnE "DateTime(Offset)?\.(Now|UtcNow)|TimeProvider\.System" tests/` returns nothing.
6. No logic in tests: `grep -rnE "\b(if|else|for|foreach|while|switch|try|catch)\b|\?[^.?\[]*:" tests/CampusMarket.UnitTests --include="*Tests.cs"`
   returns nothing (check any hit by hand; a `?` in a nullable type like `string?` is fine).
7. Naming: every `[Fact]`/`[Theory]` method matches `^Given_[A-Za-z0-9]+_When_[A-Za-z0-9]+_Then_[A-Za-z0-9]+$`,
   every test class name ends in `Tests` and matches a production class, and every test file sits in the
   folder that mirrors its production file.
8. Every test has three blocks separated by single blank lines (two for tests with nothing to arrange), and
   no `// Arrange`, `// Act`, `// Assert` comments.
9. No `Assert.` calls: `grep -rn "Assert\." tests/` returns nothing.
10. `coverage/report/index.html`, `coverage/report/SummaryGithub.md`, `COVERAGE.md`, `.config/dotnet-tools.json`
    and the README section exist.

Finally, report: the files created and changed, the number of tests, the line/branch/method coverage from
`SummaryGithub.md`, every exclusion and unreachable branch, and anything you could not cover without
changing production code.
