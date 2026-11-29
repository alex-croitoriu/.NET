# CampusMarket

A second-hand marketplace for campus life: textbooks, problem sets, laptops and lab equipment. Its AI module answers the question every seller has: **"what should I ask for it?"**

**Stack:** .NET 10 minimal APIs, vertical slices, hand-written CQRS, Repository + Unit of Work, EF Core with SQLite, `Result<T>`, `TimeProvider`, ML.NET, xUnit with hand-written fakes, Postman.

## 1. Team

| Name |
|------|
| _Adam Alessia-Nicoleta_ |
| _Croitoriu Alex_ |
| _Leonte Luca_ |
| _Pîrvan Ana-Maria_ |
| _Tofan Anastasia-Maria_ |

## 2. Scope

| | |
|---|---|
| Aggregates (3) | `Listing`, `Member`, `Reservation` |
| Business slices (9) | `CreateMember`, `CreateListing`, `PublishListing`, `GetListings`, `GetListingById`, `ReserveListing`, `CancelReservation`, `ConfirmSale`, `GetMyReservations` |
| Hard rule | Two buyers reserve the same listing at the same moment: one succeeds, the other gets **409** from the `Version` check |
| AI slice | `SuggestPrice`: ML.NET regression for a suggested price |


## 3. Domain and rules

- **Listing:** title, category, condition (`New`, `Good`, `Worn`), asking price, `Status` (`Draft`, `Active`, `Reserved`, `Sold`) and a `Version` for optimistic concurrency.
- A reservation **expires after 48h** (read from `TimeProvider`).
- A buyer can hold **at most 3 active reservations**.
- A seller cannot reserve their own listing, and a sold listing cannot be reserved.
- The price suggestion is **never applied automatically**: the seller decides.


```mermaid
stateDiagram-v2
    [*] --> Draft : CreateListing
    Draft --> Active : PublishListing
    Active --> Reserved : ReserveListing
    Reserved --> Active : CancelReservation / expires after 48h
    Reserved --> Sold : ConfirmSale
    Sold --> [*]
```

## 4. Use cases

```mermaid
flowchart LR
    Seller([Seller])
    Buyer([Buyer])

    Seller --> A((Create member))
    Seller --> B((Create listing))
    Seller --> C((Ask for price suggestion))
    Seller --> D((Publish listing))
    Seller --> E((Confirm sale))
    Buyer --> F((Browse and filter listings))
    Buyer --> G((View listing))
    Buyer --> H((Reserve listing))
    Buyer --> I((Cancel reservation))
    Buyer --> J((View my reservations))
```

Typical flow: the seller asks for a price suggestion, creates and publishes the listing; a buyer finds it, reserves it, and the seller confirms the sale.

```mermaid
sequenceDiagram
    actor S as Seller
    actor B as Buyer
    participant API

    S->>API: POST /api/v1/listings/price-suggestion
    API-->>S: suggested price and range
    S->>API: POST /api/v1/listings
    S->>API: POST /api/v1/listings/{id}/publish
    B->>API: GET /api/v1/listings?category=...
    B->>API: POST /api/v1/listings/{id}/reservations
    API-->>B: 201 (expires in 48h)
    S->>API: POST /api/v1/listings/{id}/confirm-sale
    API-->>S: 200 (Sold)
```

## 5. Architecture and API

One .NET 10 minimal API organized in vertical slices (request, validation, handler and endpoint per use case). Expected errors are returned as `Result<T>` and mapped to problem details in one place, `ToProblem()` (400, 401, 403, 404, 409, 503).

The full, always-current endpoint reference is the Swagger documentation (see [API documentation](#api-documentation-swagger)).


| Slice | Endpoint |
|-------|----------|
| CreateMember | `POST /api/v1/members` |
| CreateListing | `POST /api/v1/listings` |
| PublishListing | `POST /api/v1/listings/{id}/publish` |
| GetListings | `GET /api/v1/listings?category=&minPrice=&maxPrice=&page=&pageSize=` |
| GetListingById | `GET /api/v1/listings/{id}` |
| ReserveListing | `POST /api/v1/listings/{id}/reservations` |
| CancelReservation | `DELETE /api/v1/reservations/{id}` |
| ConfirmSale | `POST /api/v1/listings/{id}/confirm-sale` |
| GetMyReservations | `GET /api/v1/members/{memberId}/reservations` |
| SuggestPrice | `POST /api/v1/listings/price-suggestion` |

## 6. Hard rule: concurrent reservations

`Listing.Version` is an EF Core concurrency token, incremented on every change. Two buyers load the same version; the first `UPDATE ... WHERE Version = @loaded` wins, the second affects zero rows, EF Core throws `DbUpdateConcurrencyException`, and the Unit of Work turns it into a conflict that the endpoint returns as **409**.

```mermaid
sequenceDiagram
    actor A as Buyer A
    actor B as Buyer B
    participant API
    participant DB as SQLite

    A->>API: reserve (Version 4)
    B->>API: reserve (Version 4)
    API->>DB: UPDATE ... WHERE Version = 4 (A)
    DB-->>API: 1 row affected
    API-->>A: 201 Created
    API->>DB: UPDATE ... WHERE Version = 4 (B)
    DB-->>API: 0 rows affected
    API-->>B: 409 Conflict
```

## 7. AI module: SuggestPrice (ML.NET)

- **Model:** regression with FastTree (`Microsoft.ML.FastTree`).
- **Features:** category, condition, product age in months, list price. **Label:** the price it actually sold for.
- **Data:** first a **synthetic** CSV (clearly marked as synthetic, not real student data), later real sales from `Listing` rows with `Status = Sold`.
- **Train tool:** a separate console tool produces `price-model.zip`; the API only loads it at startup.
- **Endpoint:** `POST /api/v1/listings/price-suggestion` returns a suggested price and a range (± the RMSE measured on the test set).


## 8. Testing

- **xUnit with hand-written fakes** (including a fake `TimeProvider`) for business rules and handlers, e.g. a reservation at 47h59 is still active and at 48h it is expired.
- **Integration test** for the `Version` check using two `DbContext` instances.
- **Postman collections** for all slices, including a two-buyer race (one 201, one 409).

## 9. Project plan

| Step | Goal | Result |
|------|------|--------|
| 1. Kick-off | Team formed, private repo, plan in this README | README merged, issues created |
| 2. Skeleton | Solution setup, `Result<T>`, `TimeProvider`, EF Core + SQLite, Repository + UoW, CI | Build and tests green |
| 3. Listings and members | `CreateMember`, `CreateListing`, `PublishListing`, `GetListings`, `GetListingById` | Postman requests pass |
| 4. Reservations | `ReserveListing` with the `Version` check, `CancelReservation`, `ConfirmSale`, `GetMyReservations` | All rules tested, race returns 201 + 409 |
| 5. AI module | Synthetic CSV, Train tool, `SuggestPrice`, baseline comparison | MAE and R2 reported |
| 6. Final | Postman collections finished, retrain on real sales, discuss pitfalls, demo | Release `v1.0` |

The AI work (step 5) can start in parallel once the skeleton exists, since it only depends on the model contract.

## 10. Running the API (domain + in-memory repositories step)

1. Install the .NET 10 SDK, then run `dotnet run` in this folder; the API listens on `http://localhost:5080`.
2. In Postman choose **Import**, select `CampusMarket.postman_collection.json` (the `baseUrl` variable already points to port 5080).
3. Run the collection top to bottom with the Collection Runner (data lives in memory, so restart the API before running it again).

## API documentation (Swagger)

The API describes itself with OpenAPI 3.1, built at runtime from the endpoint code (`Infrastructure/OpenApi`), so it cannot drift from what the API really does. Both pages are served **in Development only**, which is what `dotnet run` uses (`Properties/launchSettings.json`).

1. Run `dotnet run` in the repository root.
2. Open **http://localhost:5080/swagger** for the interactive Swagger UI, or **http://localhost:5080/openapi/v1.json** for the raw document (Postman can import it too).
3. To call a protected route (lock icon): expand `POST /api/v1/auth/login`, choose **Try it out**, log in with a seeded account (`ana.pop@campus.ro` or `ion.rusu@campus.ro`, password `campus-pass-123`), copy `accessToken`, press **Authorize** and paste it. The token stays set across page reloads.

What each operation shows: a summary and description, path and query parameters with their meaning, request and response schemas (enums as strings), every error status the handler can return as `application/problem+json`, and a `401` on every route that needs a token. `tests/CampusMarket.IntegrationTests/OpenApi/OpenApiDocumentTests.cs` fails if a slice is missing from the document, lacks a summary or description, or its lock doesn't match the real authorization rules.

## Tests and coverage

1. Install the .NET 10 SDK, then run `dotnet tool restore` once in the repository root.
2. Unit tests: `dotnet test tests/CampusMarket.UnitTests` (fails if Domain + handler coverage drops below 100%).
3. Raw coverage is written to `coverage/coverage.cobertura.xml`.
4. HTML report: `dotnet tool run reportgenerator -reports:coverage/coverage.cobertura.xml -targetdir:coverage/report "-reporttypes:Html;MarkdownSummaryGithub"`.
5. Open `coverage/report/index.html`; every exclusion is justified in `COVERAGE.md`.
