---
name: code-review-c
description: Read-only code review of everything the four other skills produced in a vertical-slice ASP.NET Core API (CampusMarket, or a classmate's repo of the same assignment) - 1. CQRS commands/queries/handlers, 2. EF Core + SQLite repositories, 3. unit tests and coverage, 4. integration tests. Returns exactly one Markdown table (# | File:Line | Severity | Category | Problem | Proposed fix), preceded by a one-line summary with counts, with rows sorted by severity. Every row cites a real file and line that was re-opened and verified. Categories are fixed (Slice boundaries, CQRS violations, Domain invariants, Test quality, Naming, Error handling). If nothing is wrong it says so instead of inventing problems. Writes the result into REVIEW.md at the root of the current repository (creates the file, appends a section for a newly reviewed repository, or replaces that repository's section on a re-run). Use when asked to "review the code", "run the code review", "produce REVIEW.md", or to review another repository by path. Never edits any other file, and never touches the reviewed code.
argument-hint: "[path to the repository root; defaults to the current repository]"
allowed-tools: Read, Grep, Glob, Write, Edit, Bash(git status:*), Bash(git ls-files:*), Bash(git log:*), Bash(git diff:*), Bash(git rev-parse:*), Bash(git remote:*)
---

# Code review 

This skill runs last and reviews the output of all four earlier parts of the assignment:

| Part | Skill that generated it | What you review |
|------|-------------------------|-----------------|
| 1 | `cqrs` | `Features/`: commands, queries, handlers, endpoints, `Result`, DI registration |
| 2 | `efcore-sqlite-repositories` | `Infrastructure/Persistence/`: `DbContext`, configurations, EF repositories, `Program.cs` wiring |
| 3 | `unit-testing` | `tests/*UnitTests/`, `COVERAGE.md`, coverage settings in the test `*.csproj` |
| 4 | `integration-testing` | `tests/*IntegrationTests/`: factory, test base, one test class per slice |

`Domain/` is reviewed as well, because every part depends on its invariants. Cover all four parts in
every review; do not stop after `Features/`.

You review the code. You do **not** change it. You produce the summary line and the table described
under "Output format", write them into `REVIEW.md` (see "Writing REVIEW.md"), and show the same text in
your answer.

**Target.** If `$ARGUMENTS` is a path, review the repository at that path. Otherwise review the current
repository. Every path you write in the table is **relative to the target's root** and uses forward slashes.

**Home repository.** The current working repository (`git rev-parse --show-toplevel` run in the working
directory). `REVIEW.md` always lives at its root, even when the target is a classmate's repository: the
deliverable is one `REVIEW.md` in your repo holding your review and your classmate's.

## Hard constraints

1. **Read-only for code.** The **only** file you may create or change is `REVIEW.md` at the root of the
   home repository. Never use Edit, Write or NotebookEdit on any other file, and never write anything
   inside a classmate's repository. Never run a command that writes to a repository: no `dotnet build`,
   `dotnet test`, `dotnet run`, `dotnet format`, `dotnet restore`, no `git checkout`, `git stash`,
   `git add` or `git commit`, and no redirect (`>`). (`dotnet test` would rewrite `coverage/`, and
   build/restore write `bin/` and `obj/`.) Run `git status --porcelain` in the target and in the home
   repository first and last; apart from `REVIEW.md` in the home repository, the output must be the same
   both times. Do not commit `REVIEW.md`; the user commits it.
2. **No invented issues.** Report only what you can point to in a file at a line. No guesses ("might",
   "could possibly"), no generic advice ("consider adding logging"), no personal style preferences, no
   finding about code you did not open. When you are not sure, leave it out.
3. **Fixed vocabulary.** Only the three severities and the six categories below. A problem that fits none
   of the six categories is not reported.
4. **One finding per row.** The same defect repeated in several files gives one row per file, each with
   its own line. Do not merge them into one row and do not write "and others".
5. Do not review generated or vendored output: `bin/`, `obj/`, `coverage/`, `.idea/`, `.vs/`,
   `*.Designer.cs`, `Migrations/`, `*.g.cs`.

## Severities (use exactly these words)

| Severity | Meaning | Examples |
|----------|---------|----------|
| **Critical** | Wrong behavior or a broken assignment rule a user or grader will hit: data corruption, an unhandled exception that returns 500 for an expected failure, a query that changes state, a forbidden library, a test that cannot fail. | Handler lets `DomainException` escape; GET handler calls `UpdateAsync`; MediatR or Moq referenced; FluentAssertions 8.x; integration test with no assertion. |
| **Major** | Breaks a rule of the architecture or of the test guidelines, but the app still behaves correctly today. | Business logic in an endpoint; `DateTime.UtcNow` in a handler; integration test that does not check the database; test depends on another test's data; wrong status for an error type. |
| **Minor** | Local and cheap to fix, no behavior impact. | Name not following the convention; AAA blocks not separated by blank lines; a test file in the wrong folder. |

## Categories (use exactly these names)

- **Slice boundaries**: a use case reaches into another slice, shared code that belongs in a slice (or
  the reverse), `Domain/` depending on `Features/`, `Infrastructure/` or ASP.NET Core, a slice
  folder missing one of its files, or a handler depending on `Infrastructure/` types.
- **CQRS violations**: a query changes state, a command and a query mixed in one handler, logic in
  the endpoint instead of the handler, handlers not behind an interface or not resolved through DI, a
  mediator library, a handler depending on another handler.
- **Domain invariants**: an entity built or mutated bypassing its factory or methods (public setters
  written from outside, `new` instead of `Create`, a status assigned directly), a rule enforced in a
  handler or endpoint that the domain does not enforce, a value object that accepts invalid state.
- **Test quality**: anything that breaks the unit or integration test rules (see the checklist).
- **Naming**: file, type, method or test names that break the conventions.
- **Error handling**: throwing for expected failures, catching too broadly, a wrong `ErrorType` or
  HTTP status, a missing `UnreachableException` arm, errors without a `ProblemDetails` body, a
  swallowed exception, a `CancellationToken` not passed through, sync-over-async (`.Result`, `.Wait()`).

## Procedure

### 1. Learn the target (always, before judging anything)

1. `git ls-files` to get the file list (falls back to Glob `**/*.cs` if it is not a git repository).
2. Read the target's own rules, if present: `.claude/skills/*/SKILL.md`, `README.md`, `COVERAGE.md`.
   **The target's own rules take precedence over the CampusMarket defaults below** when they differ
   (for example a classmate who named their result type `OperationResult` or maps Publish conflicts to 400
   on purpose). Report only deviations from the rules the target follows, or from the assignment rules
   that apply to everyone (listed under "Assignment rules").
3. Read every file under `Domain/` (or the target's equivalent) and every handler, command, query and
   endpoint, every file under `Infrastructure/` (DbContext, configurations, EF repositories), plus
   `Program.cs`, every `*.csproj` and every test file. You may grep to locate code,
   but read the surrounding lines before you write a finding.

### 2. Assignment rules (apply to every repository)

- Create/Update/Delete (and other state changes) are **commands**; GetById/GetAll are **queries**.
  One folder per use case containing its command or query, handler, request/response and endpoint.
- Hand-written handlers behind small interfaces, resolved through DI. **No mediator library**
  (MediatR, Mediator, Wolverine, Brighter, ...).
- Handlers return a result type for expected failures (not found, validation, conflict) and **never
  throw** for them. Endpoints only map the result to an HTTP status.
- **Queries never change state.**
- Persistence: EF Core + SQLite implementations of the **same** repository interfaces.
- Unit tests: xUnit + FluentAssertions pinned to **7.\*** ; class `<ClassUnderTest>Tests`; methods
  `Given_<state>_When_<action>_Then_<expected>`; Arrange-Act-Assert with blank lines between blocks;
  one behavior per test; no `if`/loops in tests; `[Theory]` for input variants; hand-written fakes,
  **no mocking library**; a fake clock instead of `DateTime.Now`; no dependence on test order; tests
  mirror the production folder structure; assert behavior, not implementation details; 100% coverage of
  domain and handlers, with every exclusion listed with a justification.
- Integration tests: `WebApplicationFactory<Program>`, in-memory SQLite with one connection kept open
  for the test's lifetime, a fresh database per test, real HTTP calls; every test asserts **status
  code, response body and database state**; at least one happy path and one failure per slice;
  Given_When_Then naming.

### 3. CampusMarket defaults (used when the target has no rule of its own)

- Slices: `Features/<Area>/<UseCase>/` with `<UseCase>Command.cs` or `<UseCase>Query.cs`,
  `<UseCase>Handler.cs`, `<UseCase>Endpoint.cs`, and `<UseCase>Request.cs`/`<UseCase>Response.cs` when
  the use case has a body or returns one. Commands and queries are `sealed record`; handlers are
  `sealed class` with a primary constructor; endpoints are `static class` with `Map(RouteGroupBuilder)`.
- Shared types live in `Features/Common/` (`Result`, `Result<T>`, `Error`/`ErrorType`,
  `ICommandHandler<>`, `ICommandHandler<,>`, `IQueryHandler<,>`, `ApiProblems`, `Paging`).
- Handlers depend only on repository interfaces and `TimeProvider`. The only allowed `try/catch` is
  `catch (DomainException)` around the synchronous domain call, with no `await` inside the `try`.
- Status mapping: `Validation → 400`, `NotFound → 404`, `Conflict → 409`, all with a `ProblemDetails`
  body. The endpoint's `switch` on `ErrorType` ends with `_ => throw new UnreachableException(...)`.
- Handlers registered as `AddScoped` in `Add<Area>Handlers`, called from `Program.cs`.

### 4. Checklist (search, then read and confirm each hit)

The grep patterns are where to look, not findings in themselves. Every hit must be read in context.

**CQRS violations**
- Query handlers (`*Query*`, `Get*Handler.cs`) calling `AddAsync(`, `UpdateAsync(`, `DeleteAsync(`,
  `SaveChanges`, or a mutating domain method (`.Update(`, `.Publish(`, `.Reserve(`, `.Cancel`, `.Confirm`). → Critical
- Endpoints (`*Endpoint.cs`) that take a repository, `DbContext` or `TimeProvider`, call domain
  methods, contain `try`/`catch`, LINQ over business data, or an `if` on business data. → Major
- `PackageReference` to a mediator library in any `*.csproj`. → Critical
- A handler that injects another handler, or a handler that is not registered in DI / is created with
  `new` in an endpoint. → Major

**Error handling**
- `throw` in a handler for not-found, validation or conflict; `catch (Exception` or a bare `catch` in
  `Features/`; a `DomainException` that can escape a handler (domain call outside any `try`). → Critical
- `.Result`, `.Wait()`, `GetAwaiter().GetResult()` in production code. → Major
- A repository call in a handler without the `CancellationToken`. → Minor
- An `ErrorType` mapped to the wrong status, an error status without a `ProblemDetails` body, or a
  `switch` with no default arm. → Major
- An `await` inside the `try` that wraps a domain call (a database failure would be mis-reported). → Minor

**Domain invariants**
- `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now`/`UtcNow` in `Domain/` or `Features/`
  (time must come from `TimeProvider` or a parameter). → Major
- Domain entities with public setters assigned from outside the domain, `new Listing(`/`new Member(`
  outside `Domain/` and EF configuration, or a status field set directly. → Major
- A domain method that does not enforce a rule the code clearly relies on, and you can name the input
  that breaks it (for example a negative price accepted by `Money.Create`). Cite the input. → Critical

**Slice boundaries**
- A file under `Features/<Area>/<UseCaseA>/` using a type from `Features/<Area>/<UseCaseB>/` other
  than via `Features/Common/`. → Major
- `Domain/` with a `using` of `Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore`, `Features` or
  `Infrastructure`. → Major
- A handler with a `using` of `Infrastructure`, `Microsoft.AspNetCore`, or that returns a domain entity
  instead of a response DTO. → Major
- A use-case folder missing its command/query, handler or endpoint file. → Minor
- A repository interface whose signature differs between `Domain/` and `Infrastructure/` (the EF
  implementation must keep the same interface). → Major

**Persistence (part 2)**: report each hit under the category named in brackets
- An EF repository that breaks the interface's return contract: `AddAsync` not returning `false` for
  an existing Id, `UpdateAsync`/`DeleteAsync` not returning `false` for a missing entity, `GetByIdAsync`
  throwing instead of returning `null`. [Error handling] → Critical
- An EF repository method that ignores its `CancellationToken` (not passed to `ToListAsync`,
  `FindAsync`, `SaveChangesAsync`, ...), or calls sync `SaveChanges()`/`ToList()` inside an async method.
  [Error handling] → Minor
- `GetByIdAsync` or `GetAllAsync` that does not load what the domain needs (for example `Listing`
  without `.Include(l => l.Reservations)`), so a rule like `EnsureCanBeDeleted` silently passes on an empty
  collection. [Domain invariants] → Critical
- An EF configuration that bypasses a value object (`Money`, `Email` stored as loose columns that can be
  read back invalid), or a public setter/parameterless public constructor added to an entity for EF.
  [Domain invariants] → Major
- A database constraint that duplicates or changes a domain rule (a unique index the in-memory version
  did not have). [Domain invariants] → Minor
- Leftover in-memory repositories still registered in `Program.cs`, a second DI registration of the same
  repository interface, or `DbContext`/repositories not registered as Scoped. [Slice boundaries] → Major
- A `Features/` or `Domain/` file that references `CampusMarketDbContext`, `DbSet` or
  `Microsoft.EntityFrameworkCore`. [Slice boundaries] → Major
- An EF package other than `Microsoft.EntityFrameworkCore.Sqlite` (and its own dependencies) in the main
  `*.csproj`, or a `Migrations/` folder when the target's skill forbids migrations. [Slice boundaries] → Minor
- Configuration or repository files not named `<Entity>Configuration` / `Ef<Entity>Repository` (or the
  target's own convention). [Naming] → Minor

**Test quality** (`tests/**`)
- `PackageReference` to `Moq`, `NSubstitute`, `FakeItEasy`, `JustMock`, `AutoFixture`; or
  `FluentAssertions` with a version that is not `7.*`/`7.x`. → Critical
- A test method with no assertion (`Should()`, `Assert.`), or an assertion that cannot fail
  (`true.Should().BeTrue()`, asserting the value just arranged). → Critical
- An integration test that does not assert all three of status code, response body and database
  state (for a 204, the body check is `content` empty; a failure test must still check the database is
  unchanged). → Major
- A slice with no happy-path or no failure integration test. Cite the line of the test class
  declaration (or the endpoint's `Map` line if the class does not exist). → Major
- Shared mutable state between tests (`static` fields with data, a database or connection shared by
  the class fixture), `[Collection]`/ordering attributes used to force order, a test reading data
  another test created. → Major
- In-memory SQLite connection closed or disposed before the test ends, a file-based database, or the
  EF Core InMemory provider in integration tests. → Major
- `if`, `else`, `switch`, `?:`, `for`, `foreach`, `while` inside a test method body. → Major
- `DateTime.Now`/`UtcNow`, `Thread.Sleep`, `Task.Delay` in tests. → Major
- Several unrelated behaviors in one test (two Acts, or asserts on unrelated outcomes). → Minor
- Copy-pasted `[Fact]`s that differ only by input and should be a `[Theory]`. Cite the first one. → Minor
- Asserting implementation details (that a fake's method was called N times, private fields via
  reflection) instead of the observable result. → Minor
- AAA blocks not separated by one blank line, or `// Arrange`-style comments when the target's rules
  forbid them. → Minor
- A test file whose folder does not mirror the production file it tests. → Minor
- `COVERAGE.md` (or equivalent) missing, or an excluded file/filter in the `*.csproj` that is not listed
  there with a justification, or an exclusion of code that can be unit-tested (domain or handler). → Major

**Naming**
- Test class not `<ClassUnderTest>Tests`; test method not matching
  `^Given_[A-Za-z0-9]+_When_[A-Za-z0-9]+_Then_[A-Za-z0-9]+$`. → Minor
- Command not `<UseCase>Command`, query not `<UseCase>Query`, handler not `<UseCase>Handler`,
  endpoint not `<UseCase>Endpoint`, a query named like a command or the reverse (`CreateXQuery`). → Minor
- A file name that differs from the type it contains, or a namespace that does not match the folder. → Minor
- An async method without the `Async` suffix where the target's convention uses it. → Minor

### 5. Verify every finding (mandatory, before writing the table)

For each candidate row:
1. Re-open the file with Read at that line and confirm the line contains the code you describe. The
   cited line is the **first line of the offending statement** (for a missing thing: the line of the
   declaration it is missing from). Line numbers are 1-based, as Read shows them.
2. Check it is not an allowed exception: a rule in the target's own skills or README, an exclusion
   already justified in `COVERAGE.md`, test fakes deliberately using `DateTimeOffset` constants, EF
   configuration using a private constructor, the domain's own `throw new DomainException(...)`
   (throwing in the **domain** is correct; only handlers must not throw), `catch (DomainException)`
   in a handler (allowed), `new` on records, DTOs, `Error` or `ProblemDetails`.
3. Check it is not a duplicate of another row.
4. Drop the row if any check fails. A shorter, correct table is better than a long one.

## Output format (the review body, exactly this)

Line 1, the summary:

```
**Summary:** <N> findings (<c> Critical, <M> Major, <m> Minor) in <repo name> at <short commit hash>.
```

Then one blank line, then **one** Markdown table with exactly these columns:

```
| # | File:Line | Severity | Category | Problem | Proposed fix |
|:---:|:---|:---:|:---|:---|:---|
```

Rules for the table:
- Sorted by severity (**Critical**, then **Major**, then **Minor**), then by file path, then by line.
  `#` is 1, 2, 3, ... in that final order.
- `File:Line` is a single location in backticks, for example `` `Features/Listings/GetListings/GetListingsHandler.cs:27` ``.
- `Problem` is one sentence saying what is wrong and why it matters, quoting the offending code in
  backticks when it is short.
- `Proposed fix` is one or two sentences, concrete enough to apply without asking: what to change and
  to what (name the type, method, status or package version). When the code was generated by a
  skill in `.claude/skills/`, end with "Fix in the `<skill>` skill and regenerate." because generated code
  is not edited by hand.
- One line per row: no line breaks inside cells; escape `|` inside a cell as `\|`.
- No other tables, headings, notes or explanations inside the review body.

**If there are no findings**, the review body is only:

```
**Summary:** 0 findings (0 Critical, 0 Major, 0 Minor) in <repo name> at <short commit hash>. No issues found.
```

Do not add filler rows, "nice to have" suggestions or praise to avoid an empty result.

`<repo name>` is the last segment of `git remote get-url origin` without `.git` (for example
`campus-market`), or the target folder's name when there is no remote. `<short commit hash>` is
`git rev-parse --short HEAD` in the target.

## Writing REVIEW.md

The "review body" is the summary line plus the table (or the "No issues found." summary). Put it in
`<home repository root>/REVIEW.md` under a section heading that identifies the target:

```
## <repo name>
```

Directly under the heading, one line saying what was reviewed, then a blank line, then the review body:

```
Reviewed on <YYYY-MM-DD> at commit `<short commit hash>` (<"own repository" | "classmate's repository: <remote URL or path>">).
```

1. **No `REVIEW.md` yet**: create it with the title `# Code review`, one blank line, then the section.
2. **`REVIEW.md` exists, with no `## <repo name>` section**: Read it, then append the section at the
   end, separated from the previous content by one blank line. Keep everything already there unchanged.
3. **`REVIEW.md` already has a `## <repo name>` section** (a re-run on the same repository): replace
   that section only, from its heading up to the next `## ` heading or the end of the file, with the
   new section. Every other section stays byte-for-byte the same.
4. Use Edit for cases 2 and 3 and Write only for case 1. Never rewrite the whole file to change one section.
5. Section order: the home repository's own section first if it is created first; otherwise sections stay
   in the order they were added. Do not sort or reformat existing sections.

After writing, Read `REVIEW.md` back and check the section is there, contains exactly one table (or the
"No issues found." line), and that the other sections did not change.

## Example (format only: the paths, lines and problems below are invented for illustration and must never be copied into a real review)

**Summary:** 4 findings (1 Critical, 2 Major, 1 Minor) in campus-market at a1b2c3d.

| # | File:Line | Severity | Category | Problem | Proposed fix |
|:---:|:---|:---:|:---|:---|:---|
| 1 | `Features/Listings/GetListingById/GetListingByIdHandler.cs:24` | Critical | CQRS violations | The query calls `listings.UpdateAsync(listing, cancellationToken)` to bump a view counter, so a GET changes state. | Remove the `UpdateAsync` call and the counter increment from the query handler; if view counts are needed, add a separate `RecordListingView` command. Fix in the `cqrs` skill and regenerate. |
| 2 | `Features/Members/CreateMember/CreateMemberEndpoint.cs:18` | Major | CQRS violations | The endpoint checks `if (request.Email.EndsWith("@student.uvt.ro"))` itself, so a business rule lives outside the handler and the domain. | Move the check into `Email.Create` (throwing `DomainException`) and let the handler map it to `Error.Validation`. Fix in the `cqrs` skill and regenerate. |
| 3 | `tests/CampusMarket.IntegrationTests/Listings/DeleteListingTests.cs:41` | Major | Test quality | `Given_ActiveListing_When_Deleting_Then_ReturnsConflict` asserts the 409 status and body but never checks that the listing is still in the database. | After the HTTP call, load the listing with `QueryDbAsync` and assert it still exists with the same `Status` and `Version`. Fix in the `integration-testing` skill and regenerate. |
| 4 | `tests/CampusMarket.UnitTests/Domain/Listings/MoneyTests.cs:12` | Minor | Naming | The test is named `Create_NegativeAmount_Throws`, which does not follow `Given_<state>_When_<action>_Then_<expected>`. | Rename it to `Given_NegativeAmount_When_Creating_Then_ThrowsDomainException`. Fix in the `unit-testing` skill and regenerate. |

## Before you answer, check every item

1. `git status --porcelain` gives the same output as at the start in the target and in the home
   repository, except for `REVIEW.md` in the home repository (you changed no code).
2. Every row's file exists and you re-opened it at the cited line in step 5.
3. Every Severity is one of Critical / Major / Minor, and every Category is one of the six names, spelled exactly.
4. Rows are sorted by severity, then path, then line, and `#` is sequential.
5. The counts in the summary line equal the rows in the table.
6. `REVIEW.md` at the home repository root has the `## <repo name>` section with this review body, and
   every other section is unchanged.
7. Your answer contains the review body, followed by one line: `Written to REVIEW.md (section "<repo name>": created | appended | replaced).`
