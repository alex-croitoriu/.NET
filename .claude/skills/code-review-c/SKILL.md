---
name: code-review-c
description: Read-only code review of a vertical-slice ASP.NET Core API (CampusMarket, or a classmate's repo of the same assignment) against the course rules (lectures 01–08) built into this skill - 1. CQRS commands/queries/handlers with a Result-returning domain, a Unit of Work and one central ToProblem() mapping, including the reservation slices, the read side (pagination, projections, N+1) and request validation with uniform ProblemDetails errors, 2. EF Core + SQLite persistence, 3. unit tests and coverage, 4. integration tests, 5. JWT authentication and authorization. Returns exactly one Markdown table (# | File:Line | Severity | Category | Problem | Proposed fix), preceded by a one-line summary with counts, rows sorted by severity, every row verified at a real file and line. Categories are fixed (Slice boundaries, CQRS violations, Domain invariants, Security, Test quality, Naming, Error handling). If nothing is wrong it says so. Writes the result into REVIEW.md at the root of the current repository (creates the file, appends a section for a new repository, or replaces that repository's section on a re-run). Use when asked to "review the code", "run the code review", "produce REVIEW.md", or to review another repository by path. Never edits any other file.
argument-hint: "[path to the repository root; defaults to the current repository]"
allowed-tools: Read, Grep, Glob, Write, Edit, Bash(git status:*), Bash(git ls-files:*), Bash(git log:*), Bash(git diff:*), Bash(git rev-parse:*), Bash(git remote:*)
---

# Code review

**Target.** The repository at `$ARGUMENTS` if it is a path, otherwise the current repository. Paths in the
table are relative to the target's root, with forward slashes. **Home repository:** the current working
repository (`git rev-parse --show-toplevel`); `REVIEW.md` always lives at its root, also for a classmate's
repository.

**Scope.** Review all five parts, every time:
1. `Domain/` and `Features/` (entities, value objects, error catalogs, `Result`, commands, queries,
   handlers, endpoints, `ToProblem()`, DI registration, request validation and endpoint filters);
2. `Infrastructure/Persistence/`, the database wiring and the error pipeline (`AddProblemDetails`,
   `UseExceptionHandler`, any `IExceptionHandler`) in `Program.cs`;
3. `tests/*UnitTests/`, `COVERAGE.md`, the coverage settings in the test `*.csproj`;
4. `tests/*IntegrationTests/` and the Postman collection (`*.postman_collection.json`);
5. auth: `Features/Auth/`, `ICurrentUser`, `Infrastructure/Authentication/`, `Password`/`IPasswordHasher`,
   `UseAuthentication`/`UseAuthorization`, `RequireAuthorization`/`AllowAnonymous` on every route,
   `appsettings*.json`, `Properties/launchSettings.json`.

Every `Features/<Area>/<UseCase>/` folder is a slice; list them from `git ls-files 'Features/*'`
(CampusMarket has 17, including ReserveListing, ConfirmSale, CancelReservation, GetMyReservations, Login,
GetCurrentMember).

**Rule order.** (1) The course rules in the checklist below (tagged L01–L08) apply to every repository
and **override** the target's own skills and README. (2) Accepted deviations are never reported.
(3) The target's own documented rules apply where the course says nothing. (4) The reference design
below applies when the target has no rule of its own.

## Hard constraints

1. **Read-only.** The only file you may create or change is the home repository's `REVIEW.md`. No Edit
   or Write on anything else; no `dotnet build/test/run/format/restore`, no `git checkout/stash/add/commit`,
   no redirects (`>`). Run `git status --porcelain` in the target and the home repository first and last:
   apart from `REVIEW.md`, the output must not change. Do not commit `REVIEW.md`.
2. **No invented issues.** Only what you can point to at a file and line, in code you opened. No guesses,
   generic advice or style preferences. When unsure, leave it out.
3. **Fixed vocabulary.** Severities: Critical, Major, Minor. Categories: the seven below, as named in the
   checklist.
4. **One finding per row.** A defect repeated in several files is one row per file, never "and others".
5. Skip generated output: `bin/`, `obj/`, `coverage/`, `.idea/`, `.vs/`, `*.Designer.cs`, `*.g.cs`, the
   generated files in `Migrations/`.

## Severities and categories

- **Critical**: a user or grader hits wrong behavior: data loss, a 500 for an expected failure, a query
  that changes state, a forbidden library, a test that cannot fail or a project that does not compile, one
  member acting as another.
- **Major**: breaks a course rule or test guideline, but behaves correctly today.
- **Minor**: local, cheap to fix, no behavior impact.

Categories: **Slice boundaries** (layer and slice dependencies, persistence responsibilities in the wrong
layer), **CQRS violations** (command/query separation, endpoint logic, handler contracts and registration,
read-side efficiency), **Domain invariants** (entities, value objects, rules the domain must enforce,
database constraints behind them), **Security**, **Test quality**, **Naming** (also error messages
defined outside their catalog or twice), **Error handling** (throwing or catching wrongly, statuses,
`ToProblem()`, cancellation, sync-over-async, route constraints and `Location` headers).

## Accepted deviations (CampusMarket; never report)

A classmate may document their own in their README.
- Handler methods named `HandleAsync`; `LoginCommand` changes no state.
- Endpoints return `Results<success, ProblemHttpResult>` instead of listing each error type.
- `PublishListing` and `ConfirmSale` answer 200 with a body, not 204.
- Error responses are `application/problem+json`.
- `DateTimeOffset` from `TimeProvider.GetUtcNow()` instead of UTC `DateTime`, while no query compares or
  sorts it in SQL.
- `Money.Amount` stored as `double`; `ComplexProperty` loads `Money` without `Money.Create`.
- `Reservation.Create` is `internal` and does not re-validate (only `Listing.Reserve` calls it). The
  `_ = ...Confirm()` / `_ = ...Expire()` discards in `Listing`, each with a comment saying why it cannot fail.
- `ErrorType` also has `Unauthorized` (401) and `Forbidden` (403).
- `Error(ErrorType Type, string Message)` has no `Code`; errors are told apart by type and message.
- No `ICommand<TResult>`/`IQuery<TResult>` marker interfaces and no `Unit` type: commands and queries are
  plain `sealed record`s, and void commands use the non-generic `ICommandHandler<TCommand>` returning `Result`.

## Reference design (CampusMarket)

- **Slices:** `<UseCase>Command.cs`/`Query.cs`, `Handler.cs`, `Endpoint.cs`, plus `Request.cs`/`Response.cs`
  when needed. Commands/queries are `sealed record`; handlers `sealed class` with a primary constructor;
  endpoints `static class` with `Map(RouteGroupBuilder)`.
- **Domain:** `Result`, `Result<T>`, `Error`/`ErrorType`, `Guard`, `IUnitOfWork`,
  `ConcurrencyConflictException`, `UniqueConstraintException` in `Domain/Common`. Entities have
  `private X() {}`, `private init` identity fields, `private set` for the rest, `= null!` placeholders, and
  are built only in their factory. Factories and value objects return `Result<T>`; state changes return
  `Result`. One error catalog per entity (`ListingErrors`, `MemberErrors`, `ReservationErrors`); value
  objects and `Guard` create errors inline; editing a Reserved/Sold listing is `Validation`.
- **Reservations** live inside `Listing` and change only through `Reserve`, `CancelReservation`,
  `ConfirmSale`; status Active → Cancelled/Confirmed/Expired, never back. `Reserve` checks in the domain:
  buyer is not the seller, listing is `Active`, buyer holds fewer than `MaxActiveReservationsPerBuyer`
  (counted by the handler through `GetByBuyerIdAsync`). Lifetime 48h; every mutating call first releases a
  lapsed reservation; `GetMyReservations` reports `Expired` without saving.
- **Handlers:** command handlers use repositories, `IUnitOfWork`, `TimeProvider`, `IPasswordHasher`,
  `IAccessTokenIssuer`. The only `try/catch` is around `SaveChangesAsync`: `ConcurrencyConflictException`
  → `Error.Conflict` where existing rows are updated or deleted, `UniqueConstraintException` →
  `MemberErrors.EmailAlreadyUsed` in `CreateMember`/`UpdateMember`. Query handlers get no `IUnitOfWork`.
  `ToProblem()` in `Features/Common/ErrorExtensions.cs`: Validation 400 "Bad request", Unauthorized 401,
  Forbidden 403, NotFound 404 "Not found", Conflict 409, default `UnreachableException`.
- **Persistence:** `CampusMarketDbContext : DbContext, IUnitOfWork`, Scoped, with
  `AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CampusMarketDbContext>())`; its
  `SaveChangesAsync(bool, CancellationToken)` override translates `DbUpdateConcurrencyException` and SQLite
  unique violations (code 2067) into the two domain exceptions. Repositories: `Add`, `Remove` and the reads
  that are needed; tracked reads feed commands, `AsNoTracking()` reads only display or count. `Listing`
  auto-includes `Reservations`. `Money` is a `ComplexProperty`; `Members.Email` has a unique index.
- **Auth:** JWT HS256 from `IAccessTokenIssuer` with `TimeProvider`; only claim `sub` = member id;
  validation sets `ValidIssuer`, `ValidAudience`, `IssuerSigningKey`, `ValidAlgorithms = [HS256]`,
  `ClockSkew = TimeSpan.Zero`, all `Validate*` flags at `true`, `MapInboundClaims = false`; token lifetime
  60 minutes. `Jwt:SigningKey` comes from user secrets or `Jwt__SigningKey`, validated with
  `ValidateOnStart()` (≥ 32 bytes). Anonymous routes: `POST /members`, `POST /auth/login`, `GET /listings`,
  `GET /listings/{id}`. The actor comes only from `ICurrentUser.MemberId`. Ownership (403): only the seller
  updates, publishes, deletes or confirms the sale of a listing; only the buyer cancels their reservation;
  members update, delete and list reservations of their own account only; checked in the handler.
  `Password.Create` enforces 8–128 characters; only `IPasswordHasher` (PBKDF2) output is stored; login
  answers the same 401 for an unknown email and a wrong password.
- **Tests:** xUnit, FluentAssertions 7.\*, hand-written fakes, `FakeClock`, `FakeUnitOfWork` (`SaveCount`,
  `Conflict`). Names `Given_<state>_When_<action>_Then_<expected>`; failures `..._Then_Returns{Validation|
  Conflict|NotFound|Forbidden}...`. Coverage 100% line and method for `Domain/` and `Features/`; the only
  exclusions are `Program.cs`, `Infrastructure/`, `*Endpoint*` and `*Request`, justified in `COVERAGE.md`.
  Integration tests: `WebApplicationFactory<Program>` with `hostBuilder:reloadConfigOnChange=false`,
  in-memory SQLite kept open per test, fresh database per test, real HTTP and real tokens, shared builders
  (`NewMember`, `NewListing`, `Reserve`, `Price`) in `IntegrationTestBase`.

## Procedure

1. `git ls-files` in the target (Glob `**/*.cs` if it is not a git repository). Read its
   `.claude/skills/*/SKILL.md`, `README.md` and `COVERAGE.md`, noting documented deviations.
2. Read every file in `Domain/`, `Features/`, `Infrastructure/`, plus `Program.cs`, `appsettings*.json`,
   `Properties/launchSettings.json`, every `*.csproj`, every test file and the Postman collection. Grep only to locate; read the
   surrounding lines before writing a finding.
3. Build the route table: for each `Map<Area>Endpoints`, whether the group calls `RequireAuthorization()`,
   and any `AllowAnonymous()`/`RequireAuthorization()` per route.
4. For each command handler, note which errors it can return and whether it saves.
5. Go through the checklist, then verify (below), then write the output.

## Checklist

Each item ends with `[Category] → Severity`; in the sections without brackets (Slice boundaries and DI,
Security, Tests, Naming) the category is Slice boundaries, Security, Test quality and Naming. Grep hits are
places to look, not findings.

**Domain and Result pattern**
- A domain factory or method that throws for an expected business failure instead of returning a
  `Result` (L03); a `DomainException`-style type. [Error handling] → Major
- A handler that catches a domain exception or wraps a domain call in `try`. [Error handling] → Major
- `.Value` of a `Result` read without checking `IsFailure` first, on a path a request can reach (test
  setup and EF converters may). [Error handling] → Critical
- A discarded domain `Result` in production code without a comment saying why it cannot fail.
  [Error handling] → Major
- `Result`/`Error` declared in `Features/` while `Domain/` uses them. [Slice boundaries] → Major
- An entity without a private parameterless constructor (L03). [Domain invariants] → Minor
- Public setters, `new` on an entity outside its factory and EF, a status assigned outside its entity, a
  reservation or listing status changed outside `Listing`, or an expiry check using the wall clock.
  [Domain invariants] → Major
- `DateTime.Now/UtcNow` or `DateTimeOffset.Now/UtcNow` in `Domain/` or `Features/` (L03). [Domain invariants] → Major
- A rule the domain does not enforce, with an input that breaks it (e.g. a negative price accepted by
  `Money.Create`), including the reservation rules above. Name the input. [Domain invariants] → Critical
- A password not going through `Password.Create`, or `Member.Create` accepting a blank hash.
  [Domain invariants] → Major
- An internal `List<T>` exposed instead of `IReadOnlyList<T>` (L01); a value object that is not a record
  or is mutable (L01). [Domain invariants] → Major
- A time interval compared other than half-open (`start1 < end2 && start2 < end1`, L01).
  [Domain invariants] → Major
- A `switch`/`if` on concrete types that a new subtype would force to change (L01). [CQRS violations] → Minor
- An entity error message outside its `<Entity>Errors` catalog, or one message defined twice. [Naming] → Minor

**Commands, queries, handlers (L06)**
- A query handler using `IUnitOfWork`, `SaveChangesAsync`, `Add`/`Remove` or a mutating domain method.
  [CQRS violations] → Critical
- A command handler that changes data but never saves, or saves before the domain check.
  [CQRS violations] → Critical
- A command handler changing an entity loaded through an `AsNoTracking()` read (the change is lost).
  [Error handling] → Critical
- A command handler saving more than once per request. [CQRS violations] → Minor
- Handlers registered one by one instead of one assembly scan (`AddHandlers`); cite each registration
  method. [CQRS violations] → Minor
- A handler not registered in DI, created with `new`, or injecting another handler. [CQRS violations] → Major
- A mediator library (MediatR, Mediator, Wolverine, Brighter, ...). [CQRS violations] → Critical
- `catch (ConcurrencyConflictException/UniqueConstraintException)` away from `SaveChangesAsync`, or where it
  cannot happen (a concurrency catch around a pure insert). [Error handling] → Minor
- An ownership check in the endpoint instead of the handler. [CQRS violations] → Major

**Endpoints and HTTP (L02, L06)**
- An endpoint taking a repository, `DbContext`, `IUnitOfWork` or `TimeProvider`, calling domain methods, or
  containing `try/catch`, LINQ or an `if` on business data. [CQRS violations] → Major
- An endpoint mapping errors itself instead of `result.Error.ToProblem()`. [Error handling] → Major
- `ToProblem()` not mapping an `ErrorType` a handler can return (a 500). [Error handling] → Critical
- A wrong status for an `ErrorType`, an error without a ProblemDetails body, 401 for "not your resource" or
  403 for bad credentials. [Error handling] → Major
- `Ok(null)` or an empty `Ok` for a missing resource instead of `NotFound`. [Error handling] → Major
- Routes not grouped with `MapGroup(...).WithTags(...)` through an extension method. [CQRS violations] → Minor
- A `{id}` route parameter without `:guid`; cite each `Map...` line. [Error handling] → Minor
- A `Location` header from a hard-coded `"/api/v1/..."` string instead of a named route (`.WithName` +
  `CreatedAtRoute`), or pointing to another resource than the one created. [Error handling] → Minor
- `.Result`, `.Wait()`, `GetAwaiter().GetResult()` in production code. [Error handling] → Major
- A missing route resource answered with `Ok` and an empty list (e.g. the reservations of an unknown
  member) instead of checking the parent exists and returning `NotFound` (L07). [Error handling] → Major
- A repository or Unit of Work call without the `CancellationToken`. [Error handling] → Minor

**Read side (L07)**
- `Skip`/`Take` without `OrderBy`, or ordered only by a non-unique key (no `ThenBy(Id)` tiebreaker), so
  pages can repeat or drop rows; cite the `Skip`. [CQRS violations] → Major
- `page` or `pageSize` not checked or clamped (no lower bound of 1, no maximum such as 100), so
  `pageSize=0` or `pageSize=100000` reaches the query; name the input. [CQRS violations] → Minor
- A total count taken after `Skip`/`Take` or before the filters, so the reported total does not match the
  filtered rows. [CQRS violations] → Critical
- N+1: a query (repository call, `Count`, `Load`, lazy navigation) inside a loop or a per-item `Select`
  over a materialized list; cite the loop. [CQRS violations] → Major
- A query handler returning a domain entity, or a read-only list that is never projected into a slice
  DTO. [Slice boundaries] → Major
- An optional filter applied when its parameter is absent (a non-nullable filter parameter that always
  narrows the result). [CQRS violations] → Minor

**Validation and API errors (L08)**
- Request shape (required field, length, minimum, `Guid.Empty`) reaching the handler unchecked, with an
  input that then returns 500 or a wrong status; name the input. [Error handling] → Critical
- A business rule checked in request validation or an endpoint filter instead of the domain (it is
  duplicated and bypassed through other paths). [Domain invariants] → Major
- An endpoint filter or validation that answers 400 without a `ValidationProblem`/ProblemDetails body,
  or with field names that do not match the JSON (camelCase). [Error handling] → Minor
- No `AddProblemDetails()` + `UseExceptionHandler()` (with or without an `IExceptionHandler`) in
  `Program.cs`, so an unexpected exception or a framework 400/404/405 answers without a ProblemDetails
  body. [Error handling] → Major
- `UseExceptionHandler()` placed after the endpoints are mapped, or after middleware that can throw.
  [Error handling] → Minor
- An exception message, stack trace or inner exception returned to the client outside Development.
  [Security] → Critical
- An exception thrown for an expected business failure, which reaches the global handler as a 500.
  [Error handling] → Critical
- OpenAPI not served (`AddOpenApi`/`MapOpenApi`) or served outside Development without a reason in the
  README. [Error handling] → Minor

**Persistence (L04, L05)**
- A repository calling `SaveChangesAsync` or returning `bool` for a save. [Slice boundaries] → Major
- No `IUnitOfWork` in `Domain/`, `IUnitOfWork` not resolved from the same Scoped `DbContext`, or
  `DbContext`/repositories/`IUnitOfWork` not Scoped. [Slice boundaries] → Major
- `Features/` referencing EF Core, SQLite or `DbUpdate*` exceptions; a command handler using the `DbContext`
  directly (a query handler with `AsNoTracking()` and a projection is allowed). [Slice boundaries] → Major
- A repository interface that differs between `Domain/` and `Infrastructure/`, or a generic
  `IRepository<T>`. [Slice boundaries] → Major
- Configurations not applied through `ApplyConfigurationsFromAssembly`. [Slice boundaries] → Minor
- A uniqueness rule with only check-then-insert and no unique index. [Domain invariants] → Major
- A database unique/concurrency error answered differently from the matching pre-check. [Error handling] → Minor
- A query handler using tracked reads (no `AsNoTracking()`). [CQRS violations] → Minor
- Loading every row of a table, then filtering, sorting or paging in memory; cite the load.
  [CQRS violations] → Major
- A read that does not load what the domain needs (e.g. `Listing` without `Reservations`), or
  `GetByEmailAsync` comparing raw input instead of the normalized `Email`. [Domain invariants] → Critical
- A domain-generated id without `ValueGeneratedNever()`. [Domain invariants] → Major
- An enum without `HasConversion<string>()` or without `HasMaxLength(20)`. [Domain invariants] → Minor
- A multi-value value object stored as one converted column instead of `ComplexProperty`.
  [Domain invariants] → Major
- A `decimal`, `DateTime` or `DateTimeOffset` compared, sorted or filtered in SQL on SQLite without a
  converter that makes it comparable (only values compared in memory are fine). [Error handling] → Critical
- Startup without `GetMigrations().Any()` → `MigrateAsync()` else `EnsureCreatedAsync()`, or synchronous.
  [Error handling] → Minor
- No development-only, idempotent seeding through the factories, or seeding that is not. [Domain invariants] → Minor
- Configuration or repository files not named `<Entity>Configuration` / `Ef<Entity>Repository`. [Naming] → Minor

**Slice boundaries and DI**
- A slice using a type from another slice instead of `Features/Common/`, or an endpoint reusing another
  slice's query, handler or response; Request/Response DTOs shared between slices (L02). → Major
- `Domain/` using ASP.NET Core, EF Core, `Features` or `Infrastructure`; a handler using `Infrastructure`
  or ASP.NET Core, or returning a domain entity instead of a DTO. → Major
- JWT or ASP.NET auth types (`JwtBearer`, `ClaimsPrincipal`, `HttpContext`, ...) in a handler or `Domain/`. → Major
- A Singleton holding mutable state in a non-thread-safe collection; services registered after
  `builder.Build()`; dependencies on concrete types where the course injects an interface (L01). → Major
- A slice folder missing its command/query, handler or endpoint. → Minor

**Security** (use the route table)
- A state-changing or member-data route without authorization, other than the allowed anonymous routes;
  cite the `Map...` line. → Critical
- An `AllowAnonymous()` route injecting `ICurrentUser` (a 500). → Critical
- The actor (`SellerId`, `BuyerId`, `CallerId`, `MemberId`) taken from a request body, query string or
  route parameter instead of `currentUser.MemberId`. → Critical
- A change to a member-owned resource with no ownership check anywhere; name the request that abuses it. → Critical
- A committed signing key, password or connection-string secret (test projects may set a throwaway key). → Critical
- Weakened token validation (`Validate*` set to `false`, no `ValidAlgorithms`, key length not validated
  at startup). → Critical
- Passwords stored or compared in plain text, fast-hashed, logged, or returned in a DTO. → Critical
- A token issued with the wall clock instead of `TimeProvider`; login answering differently for unknown
  email and wrong password. → Major
- A larger `ClockSkew` or longer token lifetime than documented. → Minor

**Tests**
- A mocking library (`Moq`, `NSubstitute`, `FakeItEasy`, `JustMock`, `AutoFixture`) or FluentAssertions
  other than 7.x; a test without an assertion or with one that cannot fail; a test file that does not
  compile. → Critical
- A domain test asserting an exception for a business rule instead of the `Result`. → Major
- A domain success test that never checks the `Result` of its action. → Minor
- A command handler test class with no test proving the commit (`SaveCount`), or a save catch with no
  test. → Major
- An integration test not asserting status code, body (empty for 204) and database state (unchanged on
  failure); a slice without a happy-path or a failure test. → Major
- A protected route without a 401 test (a parameterized route table counts), an ownership rule without a
  403 test, auth faked instead of real tokens, or no test for expired token, wrong-key token and wrong
  password. → Major
- A `WebApplicationFactory` leaving config reload-on-change on (one inotify watcher per host; parallel runs
  fail with `IOException`); cite `ConfigureWebHost`. → Major
- A handler checking ownership or authentication without a unit test for the failure branch. → Major
- Shared mutable state, ordering attributes, or tests reading another test's data; an in-memory SQLite
  connection closed early, a file database, or the EF InMemory provider. → Major
- `if/else/switch/?:/for/foreach/while` in a test method body; `DateTime.Now/UtcNow`, `Thread.Sleep`,
  `Task.Delay` in tests. → Major
- Several behaviors in one test; copy-pasted `[Fact]`s that should be a `[Theory]` (cite the first);
  asserting implementation details (`SaveCount` is allowed); AAA blocks not separated by blank lines; a test
  folder not mirroring production; entity setup repeated instead of the shared builders. → Minor
- The Postman collection without a request and test for each error status the API uses (400, 404, 409,
  plus 401/403 where routes are protected), or tests that check only the status and not the
  ProblemDetails body (L08). → Minor
- `COVERAGE.md` missing, an exclusion not justified there, or an excluded file that can be unit-tested
  (domain, handlers, `ErrorExtensions`). → Major

**Naming**
- Test class not `<ClassUnderTest>Tests`; test method not matching
  `^Given_[A-Za-z0-9]+_When_[A-Za-z0-9]+_Then_[A-Za-z0-9]+$`; command/query/handler/endpoint not named
  `<UseCase>Command/Query/Handler/Endpoint` (or a query named like a command); a file name different from
  its type; a namespace not matching the folder; a missing `Async` suffix where the target uses it. → Minor

## Verify every finding (before writing)

1. Re-open the file with Read and confirm the cited line (1-based; the first line of the offending
   statement, or the declaration something is missing from) still contains what you describe.
2. Drop it if it is an accepted or documented deviation, a `COVERAGE.md`-justified exclusion, or one of:
   `throw` in `Result.Value`, the `UnreachableException` arm of `ToProblem()`, the `DbContext` throwing the
   two translated exceptions; `.Value` in test setup, builders and EF converters; EF or factories using
   private constructors and object initializers; `new` on records, DTOs, `Error`, `ProblemDetails`; test
   fakes using `DateTimeOffset` constants; a test factory's throwaway key or its `TimeProvider`/
   `LifetimeValidator` replacement; `HttpCurrentUser` throwing without a `sub` claim.
3. For a Security row, confirm the hole end to end (route table, endpoint, handler) and name the request.
4. Drop duplicates. A shorter, correct table beats a long one.

## Output

The review body is exactly:

```
**Summary:** <N> findings (<c> Critical, <M> Major, <m> Minor) in <repo name> at <short commit hash>.

| # | File:Line | Severity | Category | Problem | Proposed fix |
|:---:|:---|:---:|:---|:---|:---|
```

- Rows sorted by severity (Critical, Major, Minor), then path, then line; `#` numbered in that order.
- `File:Line` is one location in backticks.
- `Problem`: one sentence on what is wrong and why it matters, quoting short code; course rows name the
  lecture (e.g. "L05").
- `Proposed fix`: one or two concrete sentences (type, method, status or version). For code generated by a
  skill in `.claude/skills/`, end with "Fix in the `<skill>` skill and regenerate."; hand-written code
  (CampusMarket: `Features/Auth/`, `Infrastructure/Authentication/`, `tests/**/Auth/`) gets a direct fix.
- One line per row, `|` escaped as `\|`, no other tables, headings or notes in the body.
- With no findings, the body is only:
  `**Summary:** 0 findings (0 Critical, 0 Major, 0 Minor) in <repo name> at <short commit hash>. No issues found.`
- `<repo name>`: last segment of `git remote get-url origin` without `.git`, or the folder name.
  `<short commit hash>`: `git rev-parse --short HEAD` in the target.

Example row (invented, format only):

| 1 | `Infrastructure/Persistence/Repositories/EfMemberRepository.cs:18` | Major | Slice boundaries | `Add` calls `db.SaveChangesAsync()` itself, so two writes can never share a transaction (L05). | Make `Add` only call `db.Members.Add(member)` and commit through `IUnitOfWork.SaveChangesAsync` in the handler. Fix in the `efcore-sqlite-repositories` skill and regenerate. |

## Writing REVIEW.md

Put the body under `## <repo name>`, preceded by one line and a blank line:
`Reviewed on <YYYY-MM-DD> at commit `<short commit hash>` (own repository | classmate's repository: <remote URL or path>).`

1. No `REVIEW.md`: create it with `# Code review`, a blank line, then the section (Write).
2. No section for this repository: append it after one blank line (Edit); keep the rest unchanged.
3. A section exists: replace only it, up to the next `## ` or the end of the file (Edit); every other
   section stays byte-for-byte the same. Never rewrite the whole file.

Read `REVIEW.md` back: the section is there with exactly one table (or the "No issues found." line), and
the other sections are unchanged.

## Before answering

1. `git status --porcelain` unchanged in the target and the home repository, except `REVIEW.md`.
2. Every row re-opened at its line; severities and categories from the fixed lists.
3. All five parts, every slice and every state-changing route covered.
4. No accepted deviation reported; course rows name their lecture.
5. Sorted, numbered, and the summary counts match the rows.
6. Answer with the review body, then: `Written to REVIEW.md (section "<repo name>": created | appended | replaced).`
