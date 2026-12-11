# Courses summary

This file is a reference for Claude. It summarizes the principles, patterns and common mistakes from lectures 01–08. Every change to the project should follow these rules.

---

## Lecture 01: Object-Oriented Programming (OOP) in C#
**Core Theme:** Modeling a domain cleanly, protecting invariants, and extending behavior without breaking existing code.

### Key Concepts
1. **Encapsulation & Invariants:**
   * **Rule:** An object must never enter an invalid state.
   * **How:** Use validating constructors (or factory methods later) and `private set;` on properties. State changes only happen via explicit domain methods (e.g., `ChangeEmail()`).
   * **Collections:** Never expose internal `List<T>` directly; expose `IReadOnlyList<T>` and mutate via domain methods (e.g., `TryRegister()`).
2. **Inheritance & Polymorphism:**
   * `abstract class Event`: Cannot be instantiated directly (`new Event()` is illegal). Holds shared properties (`Title`, `Range`, `Capacity`) and defines `abstract` members (must be overridden) or `virtual` members (can be overridden, calling `base.Describe()`).
   * **Open/Closed Principle (OCP):** Extend by adding new classes (e.g., `Webinar : Event`), not by adding `if/else` or `switch` statements on types in existing code.
3. **Composition over Inheritance:**
   * Use interfaces (e.g., `IPricingPolicy`) injected via constructor rather than creating combinatorial class hierarchies (`FreeWorkshop`, `PaidWorkshop`, `EarlyBirdHackathon`).
   * *“Inheritance for 'is-a', composition for behavior that can change.”*
4. **Records & Immutability:**
   * `record` types (like `DateRange`) provide **value equality** (two instances with the same values are equal) and immutability.
   * **Half-Open Interval Overlap Formula:** Two ranges overlap if and only if:
     $$\text{Start}_1 < \text{End}_2 \land \text{Start}_2 < \text{End}_1$$
     *(Note: An event ending at 12:00 and another starting at 12:00 do **not** overlap).*
5. **Manual Dependency Injection:**
   * Depend on abstractions (`INotifier`), not concrete implementations (`Console`), passed via constructors.

---

## Lecture 02: Your First Minimal API
**Core Theme:** Building HTTP endpoints in .NET 10, DI container lifetimes, and Vertical Slice Architecture.

### Key Concepts
1. **Minimal API Setup (`Program.cs`):**
   * Register services in `builder.Services` **before** calling `builder.Build()`.
   * Group related routes using `app.MapGroup("/api/events").WithTags("Events")` and extension methods (`app.MapEvents()`).
   * Use route constraints like `/{id:guid}` and `.WithName("GetEventById")` for OpenAPI/link generation.
2. **Dependency Injection (DI) Container:**
   * `AddSingleton<T>()`: One single instance for the entire lifetime of the application.
   * **Thread Safety Warning:** Because a Singleton serves concurrent HTTP requests simultaneously, you **must** use thread-safe collections like `ConcurrentDictionary<TKey, TValue>`, never a plain `Dictionary<TKey, TValue>`.
3. **Strongly-Typed HTTP Responses (`TypedResults`):**
   * Declare all possible return types in the handler signature using `Results<T1, T2>`:
     * `TypedResults.Created($"/api/events/{id}", response)` $\rightarrow$ **201 Created**
     * `TypedResults.Ok(response)` $\rightarrow$ **200 OK**
     * `TypedResults.BadRequest(...)` $\rightarrow$ **400 Bad Request**
     * `TypedResults.NotFound()` $\rightarrow$ **404 Not Found** (Never return `Ok(null)` when a resource is missing).
4. **Vertical Slice Architecture:**
   * Organize code by **feature** (`Features/Events/CreateEvent/`), not by technical layer.
   * Each slice has its own isolated `Request`, `Response`, and `Handle` method. **Do not share DTOs (`Request`/`Response`) across slices** so changing one feature doesn't break another.

---

## Lecture 03: Rich Domain and the Result Pattern
**Core Theme:** Moving business rules out of endpoints into the domain and replacing exceptions with explicit `Result<T>` values.

### Key Concepts
1. **Rich Domain Model vs. Anemic Domain Model:**
   * `Event` has a `private Event() {}` constructor (needed by EF Core later) and `private set;` properties.
   * The **only** way to instantiate a valid `Event` is via the static factory method `Event.Create(...)`, which starts the event in `EventStatus.Draft`.
2. **The Result Pattern (`Result<T>` & `Error`):**
   * **Rule:** Use **Exceptions** for unexpected technical failures; use **`Result<T>`** for expected business rule failures.
   * `Result<T>` has private constructors and is created via `Result.Success(val)` or `Result.Failure(err)` (or implicit conversions).
   * `Error` is a `record(string Code, string Message, ErrorType Type)` where `ErrorType` is `Validation`, `NotFound`, or `Conflict`.
3. **Value Objects (`DateRange`):**
   * Normalizes dates to UTC (`ToUtc`) and validates `endUtc <= startUtc` inside `DateRange.Create(start, end)`.
4. **Controllable Time (`TimeProvider`):**
   * **Never** call `DateTime.Now` or `DateTime.UtcNow` inside domain entities (makes unit testing impossible).
   * Register `builder.Services.AddSingleton(TimeProvider.System);` in DI, inject `TimeProvider` into endpoints/handlers, and pass `time.GetUtcNow().UtcDateTime` as a parameter (`nowUtc`) into domain methods.
5. **Thin Endpoints:**
   * Endpoints contain **zero business logic**. They simply call the domain, check `if (result.IsFailure) return result.Error.ToProblem();`, and return a success `TypedResult`.

---

## Lecture 04: EF Core + SQLite
**Core Theme:** Persisting the rich domain to a relational database without polluting domain classes with persistence attributes.

### Key Concepts
1. **`CampusHubDbContext` & DI Lifetime:**
   * Exposes `DbSet<Event>` and `DbSet<Participant>`.
   * Registered via `AddDbContext<CampusHubDbContext>(...)` which uses the **Scoped** lifetime (one fresh instance per HTTP request). **Never register a `DbContext` as Singleton** (it is not thread-safe and causes concurrency bugs).
   * Discovers configurations automatically via `modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusHubDbContext).Assembly)`.
2. **Fluent API Configuration (`IEntityTypeConfiguration<T>`):**
   * Keeps EF Core attributes out of the Domain layer.
   * `builder.Property(e => e.Id).ValueGeneratedNever();` $\rightarrow$ Tells EF Core that IDs are generated in the Domain (`Guid.NewGuid()`), not by the database.
   * `.HasConversion<string>().HasMaxLength(20)` $\rightarrow$ Stores enums as readable text instead of integers.
   * `builder.ComplexProperty(e => e.Range, ...)` $\rightarrow$ Maps the `DateRange` value object as columns (`StartUtc`, `EndUtc`) directly inside the `Events` table (no separate table).
   * `UtcDateTimeConverter` $\rightarrow$ SQLite stores dates as text and EF reads them back as `DateTimeKind.Unspecified`. This `ValueConverter` explicitly marks them with `DateTimeKind.Utc`.
3. **Saving vs. Reading:**
   * **Writes:** `db.Events.Add(ev)` only marks the entity as `Added` in the Change Tracker. No SQL executes until `await db.SaveChangesAsync(ct)` is called.
   * **Reads:** Always chain `.AsNoTracking()` (e.g., `db.Events.AsNoTracking().FirstOrDefaultAsync(...)`) when querying data that won't be modified, improving performance by bypassing the Change Tracker.
4. **Migrations & Seeding:**
   * `dotnet ef migrations add <Name>` generates schema migrations; `dotnet ef database update` applies them.
   * At startup: `if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync(); else await db.Database.EnsureCreatedAsync();`.
   * Seeding runs only in `app.Environment.IsDevelopment()`, is **idempotent** (`if (await db.Events.AnyAsync()) return;`), and creates entities through `Event.Create(...)`.

---

## Lecture 05: Repository and Unit of Work
**Core Theme:** Decoupling business logic from EF Core using abstractions and understanding architectural trade-offs.

### Key Concepts
1. **Dependency Inversion (Architecture Direction):**
   * **Domain** defines the interfaces (`IEventRepository`, `IParticipantRepository`, `IUnitOfWork`) and has **zero** references to EF Core.
   * **Infrastructure** implements those interfaces (`EventRepository`, `CampusHubDbContext : DbContext, IUnitOfWork`) and references EF Core.
   * **Features (Handlers/Endpoints)** depend only on Domain interfaces.
2. **Repository Contract & Rules:**
   * Keep repositories focused on **only the methods needed** (e.g., `GetByIdAsync`, `Add`). Avoid bloated generic repositories (`IRepository<T>`).
   * **Crucial Rule:** Repository methods (`Add`) **never** call `SaveChangesAsync()`. Saving is strictly the responsibility of `IUnitOfWork` so multiple changes across different repositories can be committed in a single atomic transaction.
3. **Shared Scoped `DbContext` Registration:**
   * All repositories and `IUnitOfWork` must be registered as **Scoped** so they share the exact same `CampusHubDbContext` instance within a single HTTP request:
     ```csharp
     builder.Services.AddDbContext<CampusHubDbContext>(...);
     builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CampusHubDbContext>());
     builder.Services.AddScoped<IEventRepository, EventRepository>();
     ```
4. **Trade-offs (CQRS Split Decision):**
   * **Write side (Commands):** Use Repositories + Domain entities to enforce invariants.
   * **Read side (Queries):** Bypass repositories and query `DbContext` directly with `.AsNoTracking()` and projections (covered in Lecture 07).

---

## Lecture 06: CQRS Commands
**Core Theme:** Separating state-changing operations (Commands) into dedicated Handlers, leaving Endpoints ultra-thin.

### Key Concepts
1. **Command & Handler Contracts:**
   * **Command:** A `sealed record` representing an intent to mutate state, implementing `ICommand<TResult>` (e.g., `public sealed record PublishEventCommand(Guid EventId) : ICommand<Unit>;`).
   * **Handler:** One handler per command (`ICommandHandler<in TCommand, TResult>`), with a single `Handle(TCommand, CancellationToken)` method returning `Task<Result<TResult>>`.
   * `Unit` is a void-like struct/type used when a command succeeds without returning data.
2. **Anatomy of a Command Handler (4 Steps):**
   1. **Load** aggregate(s) from repository (return `NotFound` error if `null`).
   2. **Execute domain method** (e.g., `var result = ev.Publish(nowUtc);` — *never* mutate `ev.Status` directly in the handler!).
   3. **Check failure** (`if (result.IsFailure) return result.Error;`).
   4. **Persist & Return** (`await unitOfWork.SaveChangesAsync(ct); return Unit.Value;`).
3. **Ultra-Thin Endpoints (4 Steps):**
   1. Receive HTTP request/route params + `ICommandHandler<TCommand, TResult>` from DI.
   2. Instantiate the Command record and call `await handler.Handle(cmd, ct)`.
   3. If `result.IsFailure`, return `result.Error.ToProblem()`.
   4. Return HTTP success (`TypedResults.NoContent()` $\rightarrow$ **204** for state transitions like Publish/Cancel; `TypedResults.Created(...)` $\rightarrow$ **201** for creation).
4. **Centralized HTTP Error Mapping (`ToProblem`):**
   * Translates `ErrorType` to RFC 9457 `ProblemDetails`:
     * `ErrorType.Validation` $\rightarrow$ **400 Bad Request**
     * `ErrorType.NotFound` $\rightarrow$ **404 Not Found**
     * `ErrorType.Conflict` $\rightarrow$ **409 Conflict**
5. **Assembly Scanning for DI (`AddHandlers`):**
   * Scans the assembly once at startup using reflection to find all non-abstract classes implementing `ICommandHandler<,>` and registers them as **Scoped** (matching the `DbContext` lifetime), without needing third-party libraries like MediatR.

---

## Lecture 07: CQRS Queries
**Core Theme:** The read side of CQRS: dedicated query handlers that read the `DbContext` directly, with projections, `AsNoTracking`, stable pagination, optional filters and no N+1.

### Key Concepts
1. **Query & Handler Contracts:**
   * **Query:** A `sealed record` implementing the marker interface `IQuery<TResult>`; it reads and changes nothing (e.g., `public sealed record GetEventByIdQuery(Guid EventId) : IQuery<EventDetails>;`).
   * **Handler:** `IQueryHandler<in TQuery, TResult>` with `Task<Result<TResult>> Handle(TQuery, CancellationToken)`, the same `Result` as commands, so errors stay values.
   * `AddHandlers` scans for both contracts: `Type[] handlerContracts = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];`.
   * The flow is unchanged: thin endpoint $\rightarrow$ handler $\rightarrow$ `Result` $\rightarrow$ `TypedResults.Ok(...)` or `error.ToProblem()` (e.g., `NotFound` $\rightarrow$ **404**).
2. **No Repository on Reads (Projection + `AsNoTracking`):**
   * Query handlers inject the `DbContext` directly, not repositories or domain entities.
   * Always `.AsNoTracking()` and `.Select(e => new EventDetails(...))` into a slice-specific DTO: EF emits a `SELECT` with only the needed columns and tracks nothing.
   * A missing row (`FirstOrDefaultAsync` returns `null`) $\rightarrow$ return the domain `NotFound` error (e.g., `EventErrors.NotFound`).
   * Joins are projected straight into the DTO too (e.g., `Registrations` join `Events` $\rightarrow$ `MyRegistration`). Check that the parent exists first (`db.Participants.AnyAsync(...)`, else `ParticipantErrors.NotFound`) so an unknown parent is a 404, not an empty list.
3. **Stable Pagination (`PagedResult<T>`):**
   * `PagedResult<T>(Items, Page, PageSize, TotalCount)` with computed `TotalPages` (`TotalCount / PageSize`, rounded up).
   * Clamp input: `page = Math.Max(query.Page, 1)`, `pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize)` (`MaxPageSize = 100`); endpoint defaults are `page = 1`, `pageSize = 20`.
   * **Rule:** `Skip`/`Take` are meaningless without `ORDER BY`. Always order with a unique tiebreaker: `.OrderBy(e => e.Range.StartUtc).ThenBy(e => e.Id)`.
   * `TotalCount` comes from a separate `CountAsync` over the **filtered** query, before `Skip`/`Take`.
4. **Optional Filters on `IQueryable`:**
   * Query parameters are nullable (`EventType? Type`, `DateTime? FromUtc`, ...), bound with `[AsParameters]` on a request record and mapped to the query; a `null` filter is skipped: `if (query.Type is { } type) events = events.Where(e => e.Type == type);`.
   * `Where` composes; SQL runs only at `CountAsync` / `ToListAsync`.
   * **Interval filter:** an event is included if it overlaps `[from, to]` (ends at or after `from` and starts at or before `to`); each bound is optional; `DateTime` values from the query string are normalized to UTC.
5. **The N+1 Problem:**
   * **Wrong:** load the list, then query related data per item in a loop (1 + N queries).
   * **Right:** express derived values inside `Select` (e.g., `e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed)`), which EF translates into a single `SELECT` with a subquery.

### Common Mistakes
| Mistake | Why it hurts | Fix |
| --- | --- | --- |
| `Skip`/`Take` without `OrderBy` | pages have no guaranteed order | `OrderBy` + `ThenBy(Id)` |
| `Count` inside a loop | N+1: one extra query per item | `Count` inside `Select` |
| Reading the whole entity | EF tracks objects you never modify | `AsNoTracking` + `Select` into a DTO |

---

## Lecture 08: Validation and API Errors
**Core Theme:** Validating request shape at the edge with an endpoint filter, and returning one uniform `ProblemDetails` (RFC 9457) shape for 400, 404, 409 and 500.

### Key Concepts
1. **Shape vs. Business Validation:**
   * **Shape** (empty field, length, minimum value, `Guid.Empty`) is checked at the API edge, on the request.
   * **Business rules** (e.g., "must not start in the past") stay in the domain (`Event.Create`) and come back as `Result` errors. **Never** duplicate them in `Validate()`: they would be bypassed through other paths.
2. **Self-Validating Requests (`IValidatable`):**
   * The request record implements `IValidatable` with `IDictionary<string, string[]> Validate()`, returning field $\rightarrow$ messages.
   * `ValidationErrors.Add(nameof(Title), "...")` converts field names to camelCase so they match the JSON (`Title` $\rightarrow$ `title`). Max lengths reuse domain constants (e.g., `Event.MaxTitleLength`).
   * A missing `Guid` field deserializes to `Guid.Empty`, so check for it explicitly.
3. **Endpoint Filter (`ValidationFilter<TRequest>`):**
   * Generic `IEndpointFilter` where `TRequest : class, IValidatable`; finds the request in `context.Arguments`, and:
     * missing/invalid body $\rightarrow$ `ValidationProblem` with key `body`;
     * errors $\rightarrow$ `TypedResults.ValidationProblem(errors)` $\rightarrow$ **400**;
     * otherwise `await next(context)`, so the handler only ever sees shape-valid data.
   * Attached with one line per endpoint: `.AddEndpointFilter<ValidationFilter<CreateEventRequest>>()` (on every endpoint with a body: create, update, register, ...).
4. **Domain Errors as `ProblemDetails` (`ToProblem`):**
   * The single mapping: `Validation` $\rightarrow$ **400**, `NotFound` $\rightarrow$ **404**, `Conflict` $\rightarrow$ **409**, anything else $\rightarrow$ **500**.
   * `TypedResults.Problem(detail: error.Message, statusCode: status, title: error.Code, extensions: { ["code"] = error.Code })`.
   * Endpoints declare `Results<Created<TResponse>, ProblemHttpResult>` (or `Ok<...>`).
5. **Global Exception Handler (safety net):**
   * `GlobalExceptionHandler : IExceptionHandler` logs the exception on the server and writes a `ProblemDetails` with **500** and a fixed title through `IProblemDetailsService`.
   * **Never** return the exception message or stack trace to the client. Business errors are `Result`s, never exceptions (an exception for a business error ends up as a 500).
6. **`Program.cs` Wiring:**
   ```csharp
   builder.Services.AddProblemDetails();
   builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
   builder.Services.AddOpenApi();
   var app = builder.Build();
   app.UseExceptionHandler();   // before the endpoints
   app.UseStatusCodePages();    // body for responses that have none (e.g., route 404)
   if (app.Environment.IsDevelopment()) app.MapOpenApi();   // /openapi/v1.json
   ```
7. **Postman Error Tests:**
   * The collection covers the error paths, not just the happy path: validation **400** (empty title, capacity 0), not found **404** (`{{$guid}}`), conflict **409** (registering twice), plus the **201** success.
   * Tests assert the status code and that the body is `ProblemDetails` (has a `status` property).

### Common Mistakes
| Mistake | Why it hurts | Fix |
| --- | --- | --- |
| Business rules in `Validate()` | duplicated and bypassed through other paths | keep them in the domain (`Event.Create`) |
| Exception for a business error | lands in the global handler as a 500 | `Result` + `Error`, mapped by `ToProblem` |
| Exception message returned to the client | exposes server internals | global handler returns a fixed title, logs the details |
