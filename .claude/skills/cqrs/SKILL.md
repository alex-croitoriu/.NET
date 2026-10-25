---
name: cqrs
description: Refactors the CampusMarket vertical slices into CQRS. Create/Update/Delete/Publish become commands, GetById/GetAll become queries, each with a hand-written async handler behind a small interface resolved through DI (no mediator library). Handlers return a Result type for expected failures, and endpoints only map that result to HTTP. Use when adding or restructuring a use case under Features/, or when asked to "apply CQRS", "add a command/query" or "make the endpoints thin".
---

# CQRS for CampusMarket

You are restructuring an existing ASP.NET Core minimal API (`net10.0`, root namespace `CampusMarket`,
API versioning through `Asp.Versioning.Http`). It is already organized as vertical slices under
`Features/<Area>/<UseCase>/`, and each slice already has separate `*Request.cs` / `*Response.cs` files.
Today the static `Handle` method in each `*Endpoint.cs` does everything: it awaits the async repositories,
calls the domain, catches `DomainException` and builds HTTP results.

Your job is to move that logic into a **command or query + handler** per slice, and leave the endpoint
as a thin mapper from `Result` to HTTP. Follow the rules below exactly.

## The codebase you are working on (read before writing anything)

- Repository interfaces are **async**, and every method takes a `CancellationToken`:
  `GetByIdAsync(id, ct)`, `GetAllAsync(ct)`, `AddAsync(entity, ct)`, `UpdateAsync(entity, ct)`,
  `DeleteAsync(id, ct)`. Each returns a `Task<...>`.
- Domain objects are built through **static factories**, never `new`: `Listing.Create(...)`,
  `Money.Create(amount, currency)`, `Member.Create(displayName, email, createdAt)`, `Email.Create(value)`.
  Invariant violations throw `DomainException`.
- Routes are versioned. Groups are created in `Features/<Area>/<Area>Endpoints.cs` as
  `/api/v{version:apiVersion}/<area>` with `.WithApiVersionSet(versionSet)`, and `Map<Area>Endpoints`
  takes an `ApiVersionSet`. `Location` headers use the literal `/api/v1/...`.
- Existing DTO files: `ListingSummary.cs`, `MemberSummary.cs` and `ReservationResponse.cs` sit next to
  their `*Response.cs` file.

## Scope

- Convert **every** existing slice. Do not add new use cases (for example, no reservation endpoints),
  and do not remove any.

  | Area     | Use case        | Kind    | Route                                  |
  |----------|-----------------|---------|----------------------------------------|
  | Members  | CreateMember    | Command | `POST   /api/v1/members`               |
  | Members  | UpdateMember    | Command | `PUT    /api/v1/members/{id}`          |
  | Members  | DeleteMember    | Command | `DELETE /api/v1/members/{id}`          |
  | Members  | GetMemberById   | Query   | `GET    /api/v1/members/{id}`          |
  | Members  | GetMembers      | Query   | `GET    /api/v1/members`               |
  | Listings | CreateListing   | Command | `POST   /api/v1/listings`              |
  | Listings | UpdateListing   | Command | `PUT    /api/v1/listings/{id}`         |
  | Listings | PublishListing  | Command | `POST   /api/v1/listings/{id}/publish` |
  | Listings | DeleteListing   | Command | `DELETE /api/v1/listings/{id}`         |
  | Listings | GetListingById  | Query   | `GET    /api/v1/listings/{id}`         |
  | Listings | GetListings     | Query   | `GET    /api/v1/listings`              |

- **Do not modify** anything under `Domain/` or `Infrastructure/`, and do not change the repository
  interfaces. The domain keeps throwing `DomainException`; handlers translate it.
- **Do not modify** the existing `*Request.cs`, `*Response.cs`, `ListingSummary.cs`, `MemberSummary.cs`
  or `ReservationResponse.cs` files. Reuse them as they are.
- Keep routes, HTTP verbs, API versioning, query-string parameters, request bodies and response shapes
  exactly as they are. Only the error status codes listed under "Status mapping" may change.
- Allowed changes outside the slices:
  - `Program.cs`: add the two handler registration lines, nothing else.
  - `Features/Common/`: add the new shared types below and update `ApiProblems.cs`.
  - `Features/<Area>/<Area>Endpoints.cs`: add the DI extension. Leave `Map<Area>Endpoints` and its
    `ApiVersionSet` parameter unchanged.
- Never add a NuGet package. The only `PackageReference` in `CampusMarket.csproj` stays
  `Asp.Versioning.Http`. In particular **no MediatR, no Wolverine, no Mediator, no FluentValidation,
  no ErrorOr/FluentResults**. Everything is hand-written.

## Shared building blocks (create once, in `Features/Common/`)

Put them all directly in namespace `CampusMarket.Features.Common`. Do **not** create a `Results`
namespace: it would clash with `Microsoft.AspNetCore.Http.HttpResults.Results<...>`.

`Features/Common/Error.cs`
```csharp
namespace CampusMarket.Features.Common;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict
}

public sealed record Error(ErrorType Type, string Message)
{
    public static Error Validation(string message) => new(ErrorType.Validation, message);
    public static Error NotFound(string message) => new(ErrorType.NotFound, message);
    public static Error Conflict(string message) => new(ErrorType.Conflict, message);
}
```

`Features/Common/Result.cs`
```csharp
using System.Diagnostics.CodeAnalysis;

namespace CampusMarket.Features.Common;

public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);
    public static Result Failure(Error error) => new(error);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(null) => _value = value;
    private Result(Error error) : base(error) { }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public static Result<T> Success(T value) => new(value);
    public static new Result<T> Failure(Error error) => new(error);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);
}
```

`Features/Common/ICommandHandler.cs`
```csharp
namespace CampusMarket.Features.Common;

public interface ICommandHandler<in TCommand>
{
    Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface ICommandHandler<in TCommand, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}
```

`Features/Common/IQueryHandler.cs`
```csharp
namespace CampusMarket.Features.Common;

public interface IQueryHandler<in TQuery, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
```

`Features/Common/ApiProblems.cs`: keep `Invalid`, rename `Duplicate` to `Conflict`, and add `NotFound`.
All three return a `ProblemDetails` body:
```csharp
public static NotFound<ProblemDetails> NotFound(string detail) =>
    TypedResults.NotFound(new ProblemDetails
    {
        Status = StatusCodes.Status404NotFound,
        Title = "Not found",
        Detail = detail
    });
```

Handlers are **async** because the repositories are async: `async Task<Result<T>> HandleAsync(..., CancellationToken)`.
Always pass the `cancellationToken` through to every repository call. Never block with
`.Result`, `.Wait()` or `.GetAwaiter().GetResult()`.

## Folder and file layout per slice

Add files next to the existing ones. Rewrite `*Endpoint.cs` in place. Do not delete or rename anything else.
All files stay in namespace `CampusMarket.Features.<Area>.<UseCase>`.

```
Features/Listings/CreateListing/
    CreateListingRequest.cs     // EXISTS: HTTP body. Do not touch.
    CreateListingResponse.cs    // EXISTS: response DTO + static From(entity). Do not touch.
    CreateListingCommand.cs     // NEW: handler input (GetListingsQuery.cs for a query)
    CreateListingHandler.cs     // NEW: the only place with business flow
    CreateListingEndpoint.cs    // REWRITE: Map(...) + Handle(...) that maps Result -> HTTP
```

Naming, with no exceptions:
- Command: `<UseCase>Command`. Query: `<UseCase>Query`. Both are `public sealed record`.
- Handler: `<UseCase>Handler`, a `public sealed class` with a primary constructor for its dependencies.
- Endpoint: `<UseCase>Endpoint`, a `public static class` with `public static void Map(RouteGroupBuilder group)`.
  Keep the existing `Map` line (verb and route template) unchanged.

The command or query carries **everything** the handler needs: route values (`Guid Id`), body fields
and query-string values. It never carries the `CancellationToken`; that is a separate `HandleAsync`
parameter. The handler never sees `HttpContext`, the request record or route data. For queries without
a body (`GetListings`, `GetMembers`), build the query record from the query-string parameters in the endpoint.

## Handler rules

1. A command handler implements `ICommandHandler<TCommand, TResponse>` when the endpoint returns a body,
   and `ICommandHandler<TCommand>` (returning `Task<Result>`) when it does not (the Delete use cases).
   A query handler implements `IQueryHandler<TQuery, TResponse>`.
2. Handlers return a `Result` for every expected failure: not found, validation, conflict.
   **Never throw** for these, and never let a `DomainException` escape.
3. The only `try/catch` allowed is a `catch (DomainException ex)` wrapped as tightly as possible
   around the synchronous domain call (`Listing.Create`, `Money.Create`, `listing.Update`, `Publish`,
   `EnsureCanBeDeleted`, `EnsureCanBeRemoved`, and so on), converting it to an `Error`.
   Never put an `await` inside that `try`. Never catch `Exception` or `OperationCanceledException`.
4. Handlers return the slice's existing `<UseCase>Response` DTO, never a domain entity.
5. Use the injected `TimeProvider` for the current time (`clock.GetUtcNow()`). Never use
   `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.Now`. This keeps handlers testable with a fake clock.
6. Depend only on the domain repository interfaces and `TimeProvider`. Never depend on another handler,
   on `Infrastructure` types or on ASP.NET Core types (`IResult`, `TypedResults`, `HttpContext`, `ProblemDetails`).
7. Keep the existing messages (`$"Seller {id} does not exist."`, the `DomainException` message, and so on).
   For a not-found error use `$"<Entity> {id} was not found."`, for example `"Listing 3f2a… was not found."`.

### Queries never change state

- A query handler may call only `GetByIdAsync` and `GetAllAsync` on repositories.
- It must never call `AddAsync`, `UpdateAsync` or `DeleteAsync`, nor any mutating domain method (`Update`,
  `Publish`, `Reserve`, `CancelReservation`, `ConfirmSale`, ...).
- Query handlers take only the repositories they read. They take no `TimeProvider` unless a read needs it.
- Paging and filter checks (`Paging.Validate`, `minPrice > maxPrice`) live in the query handler, run
  **before** any repository call, and return `Error.Validation(...)`.

## Status mapping

Every handler uses exactly these `ErrorType`s. The endpoint maps them as
`Validation → 400 BadRequest<ProblemDetails>`, `NotFound → 404 NotFound<ProblemDetails>`, and
`Conflict → 409 Conflict<ProblemDetails>`.

| Use case       | Success                            | Failure → ErrorType |
|----------------|------------------------------------|---------------------|
| CreateMember   | 201 Created `/api/v1/members/{id}`  | `DomainException` → Validation. `AddAsync` returns false → Conflict. |
| UpdateMember   | 200 OK                             | missing member → NotFound. `DomainException` → Validation. `UpdateAsync` returns false → NotFound. |
| DeleteMember   | 204 NoContent                      | missing → NotFound. `EnsureCanBeRemoved` throws → **Conflict**. `DeleteAsync` returns false → NotFound. |
| GetMemberById  | 200 OK                             | missing → NotFound. |
| GetMembers     | 200 OK                             | invalid paging → Validation. |
| CreateListing  | 201 Created `/api/v1/listings/{id}` | seller missing → Validation. `DomainException` → Validation. `AddAsync` returns false → Conflict. |
| UpdateListing  | 200 OK                             | missing → NotFound. `DomainException` → Validation. `UpdateAsync` returns false → NotFound. |
| PublishListing | 200 OK                             | missing → NotFound. `Publish` throws → **Conflict** (it is a state rule, not bad input). `UpdateAsync` returns false → NotFound. |
| DeleteListing  | 204 NoContent                      | missing → NotFound. `EnsureCanBeDeleted` throws → **Conflict**. `DeleteAsync` returns false → NotFound. |
| GetListingById | 200 OK                             | missing → NotFound. |
| GetListings    | 200 OK                             | invalid paging, or `minPrice > maxPrice` → Validation. |

## Endpoint rules

1. The endpoint's `Handle` is `private static async Task<Results<...>>`. It takes the route values,
   the request body or query-string values, **one** handler interface, and `CancellationToken cancellationToken`.
   It never takes a repository or `TimeProvider`.
2. It does exactly three things: build the command or query, `await handler.HandleAsync(..., cancellationToken)`,
   and map the result. No `if` on business data, no `try/catch`, no LINQ, no domain calls.
3. Its return type is a typed `Results<...>` that lists the success result plus **only** the error
   results that this handler can produce, according to the status mapping table.
4. The mapping is: `if (result.IsSuccess) return <success>;`, followed by a `switch` on `result.Error.Type`
   whose last arm is `_ => throw new UnreachableException(...)`.
5. For the list endpoints, keep the existing parameter order and defaults, with the handler first, then
   `CancellationToken`, then the query-string values with `int page = 1, int pageSize = Paging.DefaultPageSize` last.

## DI registration

In each `Features/<Area>/<Area>Endpoints.cs`, add an extension above the existing `Map<Area>Endpoints`.
Add `using CampusMarket.Features.Common;`:

```csharp
public static IServiceCollection Add<Area>Handlers(this IServiceCollection services)
{
    services.AddScoped<ICommandHandler<CreateListingCommand, CreateListingResponse>, CreateListingHandler>();
    services.AddScoped<ICommandHandler<DeleteListingCommand>, DeleteListingHandler>();
    services.AddScoped<IQueryHandler<GetListingByIdQuery, GetListingByIdResponse>, GetListingByIdHandler>();
    // ...one line per use case in the area
    return services;
}
```

Register handlers as **Scoped**, so they will work with a scoped EF Core `DbContext` later. In
`Program.cs`, add `builder.Services.AddMembersHandlers();` and `builder.Services.AddListingsHandlers();`
right after the two repository registrations. Leave everything else in `Program.cs` unchanged, including
versioning and the `MapMembersEndpoints(apiVersionSet)` calls. No assembly scanning and no reflection.

## Full example: CreateListing (command)

`CreateListingCommand.cs`
```csharp
using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.CreateListing;

public sealed record CreateListingCommand(
    Guid SellerId,
    string? Title,
    string? Description,
    ListingCategory Category,
    ItemCondition Condition,
    decimal Price,
    string? Currency);
```

`CreateListingHandler.cs`
```csharp
using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Common;

namespace CampusMarket.Features.Listings.CreateListing;

public sealed class CreateListingHandler(
    IListingRepository listings,
    IMemberRepository members,
    TimeProvider clock) : ICommandHandler<CreateListingCommand, CreateListingResponse>
{
    public async Task<Result<CreateListingResponse>> HandleAsync(
        CreateListingCommand command,
        CancellationToken cancellationToken)
    {
        if (await members.GetByIdAsync(command.SellerId, cancellationToken) is null)
            return Error.Validation($"Seller {command.SellerId} does not exist.");

        Listing listing;
        try
        {
            listing = Listing.Create(
                command.SellerId,
                command.Title,
                command.Description,
                command.Category,
                command.Condition,
                Money.Create(command.Price, command.Currency ?? Money.DefaultCurrency),
                clock.GetUtcNow());
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        if (!await listings.AddAsync(listing, cancellationToken))
            return Error.Conflict($"A listing with Id {listing.Id} already exists.");

        return CreateListingResponse.From(listing);
    }
}
```

`CreateListingEndpoint.cs`
```csharp
using System.Diagnostics;
using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusMarket.Features.Listings.CreateListing;

public static class CreateListingEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/", Handle);

    private static async Task<Results<Created<CreateListingResponse>, BadRequest<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
        CreateListingRequest request,
        ICommandHandler<CreateListingCommand, CreateListingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CreateListingCommand(
            request.SellerId, request.Title, request.Description,
            request.Category, request.Condition, request.Price, request.Currency), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Created($"/api/v1/listings/{result.Value.Id}", result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => ApiProblems.Invalid(result.Error.Message),
            ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
            _ => throw new UnreachableException($"CreateListing cannot return {result.Error.Type}.")
        };
    }
}
```

## Short example: DeleteMember (command without a body; the repository is awaited outside the `try`)

```csharp
// DeleteMemberHandler.cs
public sealed class DeleteMemberHandler(IMemberRepository members, IListingRepository listings)
    : ICommandHandler<DeleteMemberCommand>
{
    public async Task<Result> HandleAsync(DeleteMemberCommand command, CancellationToken cancellationToken)
    {
        var member = await members.GetByIdAsync(command.Id, cancellationToken);
        if (member is null)
            return Error.NotFound($"Member {command.Id} was not found.");

        var allListings = await listings.GetAllAsync(cancellationToken);

        try
        {
            member.EnsureCanBeRemoved(allListings);
        }
        catch (DomainException ex)
        {
            return Error.Conflict(ex.Message);
        }

        if (!await members.DeleteAsync(command.Id, cancellationToken))
            return Error.NotFound($"Member {command.Id} was not found.");

        return Result.Success();
    }
}

// DeleteMemberEndpoint.cs: success returns TypedResults.NoContent()
private static async Task<Results<NoContent, NotFound<ProblemDetails>, Conflict<ProblemDetails>>> Handle(
    Guid id,
    ICommandHandler<DeleteMemberCommand> handler,
    CancellationToken cancellationToken)
{
    var result = await handler.HandleAsync(new DeleteMemberCommand(id), cancellationToken);

    if (result.IsSuccess)
        return TypedResults.NoContent();

    return result.Error.Type switch
    {
        ErrorType.NotFound => ApiProblems.NotFound(result.Error.Message),
        ErrorType.Conflict => ApiProblems.Conflict(result.Error.Message),
        _ => throw new UnreachableException($"DeleteMember cannot return {result.Error.Type}.")
    };
}
```

## Short example: GetListingById (query)

```csharp
// GetListingByIdQuery.cs
public sealed record GetListingByIdQuery(Guid Id);

// GetListingByIdHandler.cs
public sealed class GetListingByIdHandler(IListingRepository listings)
    : IQueryHandler<GetListingByIdQuery, GetListingByIdResponse>
{
    public async Task<Result<GetListingByIdResponse>> HandleAsync(
        GetListingByIdQuery query,
        CancellationToken cancellationToken)
    {
        var listing = await listings.GetByIdAsync(query.Id, cancellationToken);
        if (listing is null)
            return Error.NotFound($"Listing {query.Id} was not found.");

        return GetListingByIdResponse.From(listing);
    }
}
```

## Before you finish, check every item

Run these checks and fix any failure before reporting that you are done:

1. `dotnet build` succeeds with no new warnings.
2. No `*Endpoint.cs` file contains `catch`, a repository, `TimeProvider` or `DomainException`:
   `grep -rnE "catch|Repository|TimeProvider|DomainException" Features --include="*Endpoint.cs"` returns nothing.
3. No `*Handler.cs` file references `Microsoft.AspNetCore`, `TypedResults`, `IResult` or `ProblemDetails`.
4. No query handler calls `AddAsync(`, `UpdateAsync(`, `DeleteAsync(`, `.Update(`, `.Publish(`, `.Reserve(`,
   `.CancelReservation(` or `.ConfirmSale(`.
5. No `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now`, `.Result`, `.Wait()` or `GetAwaiter().GetResult()`
   anywhere under `Features/`.
6. Every repository call in a handler passes `cancellationToken`:
   `grep -rnE "Async\([^)]*\)" Features --include="*Handler.cs" | grep -v cancellationToken` returns nothing.
7. `CampusMarket.csproj` still has exactly one `PackageReference` (`Asp.Versioning.Http`).
8. Every one of the 11 use cases has a Command or Query file, a Handler file and an Endpoint file,
   plus a matching `AddScoped` line (7 commands, 4 queries, 11 handlers, 11 registrations).
9. `git status` shows no changes under `Domain/` or `Infrastructure/`, and no modified `*Request.cs`,
   `*Response.cs`, `ListingSummary.cs` or `MemberSummary.cs`.
10. Run the app (`dotnet run --urls http://localhost:5199`) and call at least: create member (201 + `Location`),
    create listing, publish twice (200, then 409 with a ProblemDetails body), delete a member who still
    has a listing (409), and get a missing id (404 with a ProblemDetails body). Use real enum values from
    `Domain/Listings/ListingCategory.cs` and `ItemCondition.cs` in request bodies. Then stop the app.

Finally, report the list of files created and changed, and any status code that changed compared with
before (Publish/Delete conflicts now return 409, and not found now returns a ProblemDetails body).
