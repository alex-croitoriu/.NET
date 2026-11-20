# Courses summary

This file is a reference for Claude. It summarizes the principles, patterns and common mistakes from lectures 01–06. Every change to the project should follow these rules.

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
