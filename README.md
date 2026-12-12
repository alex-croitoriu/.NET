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

One .NET 10 minimal API organized in vertical slices (request, validation, handler and endpoint per use case). Expected errors are returned as `Result<T>` and mapped to problem details in one place, `ToProblem()` (400, 401, 403, 404, 409, 503). Everything else also answers with problem details (`Infrastructure/ErrorHandling`): `UseStatusCodePages` fills in the empty 401/403 from the JWT middleware and the 404/405 of unknown routes, and `GlobalExceptionHandler` turns an unexpected exception into a 500 with a fixed title and the trace id (the exception is only logged). In Production the API also sends HSTS and redirects HTTP to HTTPS; behind a proxy that terminates TLS, add `UseForwardedHeaders` first. Dependabot (`.github/dependabot.yml`) opens weekly update PRs against `dev`.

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
- **Features:** category, condition, product age in months, `log(list price)` (what the item cost new). **Label:** the retained share, `sold price ÷ list price` (0 to 1). The API converts it back: `suggested = share × list price`, never above the list price.
- **Train tool:** `tools/CampusMarket.PriceTrainer` trains the model and writes `Models/price-model.zip` (the model) and `Models/price-model.json` (its metrics and the number of training sales per category). Both files are committed.
- **Loading:** the API loads both files once at startup, only if `price-model.json` says `"Target": "RetainedShare"` (`AddPricing` in `Infrastructure/Pricing`, paths in the `Pricing` section of `appsettings.json`, resolved against the content root) into a singleton `MlNetPricePredictor`, which rents a `PredictionEngine` from a pool for each prediction (an engine is not thread-safe). If a file is missing, or the model was trained for another target (an older model that predicted the price in RON), the API logs a warning and still starts; the endpoint then answers **503**.
- **Endpoint:** `POST /api/v1/listings/price-suggestion` (needs a token) returns a suggested price and a range (± the share RMSE measured on the test set × the list price, so it scales with the item), `basis` (`Model` or `ColdStart`), an optional `warning`, which data the model was trained on and when, and a note that the seller sets the price. Nothing is saved.

### Synthetic data notice

> **The training data is invented.** `tools/CampusMarket.PriceTrainer/Data/synthetic-sales.csv` is generated by the Train tool from a formula. It is **not** real student sales, and every model trained on it says so (`modelDataSource: "synthetic"` in the response).

Each row picks a random category and condition, an age (exponential, mean 24 months, capped at 240) and a list price in the category's range, then computes:

```
soldPrice = listPrice × condition × category × (0.2 + 0.8 × e^(−depreciation × ageInMonths)) × (1 ± up to 15% noise)
```

| Category | List price (RON) | Category factor | Monthly depreciation |
|---|---|---|---|
| Laptop | 2000–8000 | 0.75 | 0.025 |
| LabEquipment | 50–800 | 0.70 | 0.008 |
| Textbook | 30–200 | 0.60 | 0.012 |
| ProblemSet | 10–50 | 0.60 | 0.015 |
| Other | 20–500 | 0.55 | 0.015 |

Condition factor: New 0.9, Good 0.7, Worn 0.5. An item keeps at least 20% of its value however old it is (the 0.2 residual), and no sale is below 1 RON.

### How to train

See [`tools/CampusMarket.PriceTrainer/README.md`](tools/CampusMarket.PriceTrainer/README.md). In short, from the repository root:

```
dotnet run --project tools/CampusMarket.PriceTrainer -- generate   # synthetic CSV
dotnet run --project tools/CampusMarket.PriceTrainer -- train      # writes Models/, compares with the baseline
```

`--source db` trains on real sold listings and `--source combined` on both. Restart the API to load a new model.

### Results

Combined data (1000 synthetic rows + 1 real sale), seed 42, 80/20 train/test split. Errors in RON are the predicted share × list price against the sold price. The baseline predicts the average sold price of the item's category.

| Data | Rows | Model MAE (RON) | Model RMSE (RON) | Model R² (RON) | Share RMSE | Baseline MAE | Baseline R² |
|---|---|---|---|---|---|---|---|
| combined | 1001 | 34.58 | 97.47 | 0.9878 | 0.039 | 215.64 | 0.6480 |

The model beats the baseline: about a sixth of its error and a much higher R².

**Why the share and not the price.** The first model predicted the sold price in RON. List prices go from 10 RON (problem sets) to 8000 RON (laptops), and 8-leaf trees mixed the two, so a new 50 RON problem set was suggested 323 RON. On the same test split, predicting the share instead lowers the MAE from 52.23 to 34.58 RON overall, from 103.29 to 39.85 RON for items 0–1 months old, and from 7.53 to 1.48 RON for items under 100 RON; no prediction is above the list price any more (the old model had 7 in 200).

### Pitfalls

1. **Cold start.** One-hot encoding silently ignores a category the model never (or rarely) saw, so it would still return a confident-looking number. `price-model.json` stores the training sales per category; below `Pricing:MinSalesPerCategory` (5) the response has `basis: "ColdStart"` and a `warning`.
2. **Synthetic data teaches its own rule.** R² ≈ 0.99 only shows that the model rediscovered the formula above. It says nothing about how well it would price real student sales.
3. **Overfitting.** Train MAE is 28.50 against 34.58 RON on the test set. To keep the gap small: conservative FastTree settings (8 leaves, 100 trees, at least 10 rows per leaf), 5-fold cross-validation reported next to the test score, and training refuses to run on fewer than 30 rows.
4. **One range for everything** (fixed). The first model's range was ± one global RMSE in RON (about 100 RON): far too wide for a 20 RON problem set and too narrow for a laptop worth thousands. The error is now a share of the list price, so the range is about ±2 RON for a 50 RON problem set and ±200 RON for a 5000 RON laptop.
5. **Label caveat.** `SoldPrice` equals the asking price at the time of sale (there is no negotiation in the app), so with real data the model learns accepted asking prices, not what buyers would have paid.
6. **"List price"** means the original retail price (`OriginalPrice`), not the seller's asking price.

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
4. Google sign-in (`POST /api/v1/auth/google`) is off by default and answers 503. To turn it on locally, create an OAuth 2.0 client of type "Web application" in Google Cloud Console (APIs & Services > Credentials), add `http://localhost:5173` as an Authorized JavaScript origin, then run `dotnet user-secrets set "Google:ClientId" "<id>.apps.googleusercontent.com"` and restart the API (the startup log says whether Google sign-in is on). The endpoint takes the Google ID token the browser gets from Google Identity Services and answers with the same access token as `POST /api/v1/auth/login`, so a real end-to-end try needs the frontend button.

What each operation shows: a summary and description, path and query parameters with their meaning, request and response schemas (enums as strings), every error status the handler can return as `application/problem+json`, and a `401` (problem details too) on every route that needs a token. `tests/CampusMarket.IntegrationTests/OpenApi/OpenApiDocumentTests.cs` fails if a slice is missing from the document, lacks a summary or description, or its lock doesn't match the real authorization rules.

## Tests and coverage

1. Install the .NET 10 SDK, then run `dotnet tool restore` once in the repository root.
2. Unit tests: `dotnet test tests/CampusMarket.UnitTests` (fails if Domain + handler coverage drops below 100%).
3. Raw coverage is written to `coverage/coverage.cobertura.xml`.
4. HTML report: `dotnet tool run reportgenerator -reports:coverage/coverage.cobertura.xml -targetdir:coverage/report "-reporttypes:Html;MarkdownSummaryGithub"`.
5. Open `coverage/report/index.html`; every exclusion is justified in `COVERAGE.md`.
