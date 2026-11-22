# Code review

## .NET

Reviewed on 2026-11-21 at commit `a37c4f1` (own repository).

**Summary:** 5 findings (0 Critical, 4 Major, 1 Minor) in .NET at a37c4f1.

| # | File:Line | Severity | Category | Problem | Proposed fix |
|:---:|:---|:---:|:---|:---|:---|
| 1 | `Features/Listings/GetListings/GetListingsHandler.cs:20` | Major | CQRS violations | `listings.GetAllAsync(cancellationToken)` loads every listing (with its reservations, through `AutoInclude`) and then filters by category, status and price, sorts and pages in memory, so every request reads the whole table (L05). | Add `IListingRepository.SearchAsync(category, status, minPrice, maxPrice, sort, skip, take)` that filters, sorts and pages in SQL with `AsNoTracking()` (or a `DbContext` projection), plus a `DateTimeOffset` converter so `OrderBy(CreatedAt)` runs on SQLite. Fix in the `cqrs` skill and regenerate. |
| 2 | `Features/Members/DeleteMember/DeleteMemberHandler.cs:20` | Major | CQRS violations | `listings.GetAllAsync(cancellationToken)` loads every listing in the database only to check whether this one member still sells something (L05). | Add `IListingRepository.HasListingsBySellerAsync(Guid sellerId, CancellationToken)` (an `AnyAsync` in SQL) and change `Member.CheckCanBeDeleted` to take that `bool`. Fix in the `cqrs` skill and regenerate. |
| 3 | `Features/Members/GetMembers/GetMembersHandler.cs:17` | Major | CQRS violations | `members.GetAllAsync(cancellationToken)` loads every member and then searches, sorts and pages in memory (L05). | Add `IMemberRepository.SearchAsync(search, skip, take)` that filters, sorts and pages in SQL with `AsNoTracking()`. Fix in the `cqrs` skill and regenerate. |
| 4 | `Infrastructure/Persistence/DevelopmentSeeder.cs:37` | Major | Error handling | `_ = calculus.Publish();` and `_ = laptop.Publish();` discard domain `Result`s with no comment saying why they cannot fail. | Add a comment that both listings were just created as `Draft`, so `Publish()` cannot fail, or check `IsFailure` and throw `InvalidOperationException` for the seed. |
| 5 | `Features/Listings/ReserveListing/ReserveListingEndpoint.cs:22` | Minor | Error handling | `CreatedAtRoute(..., "GetMyReservations", new { memberId = ... })` sets `Location` to the buyer's reservation list, not to the reservation that was created (L02). | Add a `GET /api/v1/reservations/{id:guid}` route with `.WithName("GetReservationById")` and point `CreatedAtRoute` at it with the new reservation's id. Fix in the `cqrs` skill and regenerate. |

## CampusMarket

Reviewed on 2026-10-25 at commit `29a7dd5` (classmate's repository: https://github.com/ioana-onut/CampusMarket.git).

**Summary:** 0 findings (0 Critical, 0 Major, 0 Minor) in CampusMarket at 29a7dd5. No issues found.
