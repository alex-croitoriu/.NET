# Code review

## .NET

Reviewed on 2026-11-20 at commit `5306047` (own repository).

**Summary:** 3 findings (0 Critical, 3 Major, 0 Minor) in .NET at 5306047.

| # | File:Line | Severity | Category | Problem | Proposed fix |
|:---:|:---|:---:|:---|:---|:---|
| 1 | `Features/Listings/GetListings/GetListingsHandler.cs:20` | Major | CQRS violations | `listings.GetAllAsync(...)` loads every listing (with all its reservations, through `AutoInclude`) and then filters by category and price, sorts and pages in memory, so every request reads the whole table (L04 §3, L05 §4). | Add `IListingRepository.SearchAsync(category, minPrice, maxPrice, skip, take)` that filters, sorts and pages in SQL with `AsNoTracking()` (or a `DbContext` projection, the L05 read side), plus a `DateTimeOffset` converter so `OrderBy(CreatedAt)` can run on SQLite. Fix in the `cqrs` skill and regenerate. |
| 2 | `Features/Members/DeleteMember/DeleteMemberHandler.cs:20` | Major | CQRS violations | `listings.GetAllAsync(...)` loads every listing in the database only to check whether this one member still sells something (L04 §3, L05 §4). | Add `IListingRepository.HasListingsBySellerAsync(Guid sellerId, CancellationToken)` (an `AnyAsync` in SQL) and change `Member.CheckCanBeDeleted` to take that `bool`. Fix in the `cqrs` skill and regenerate. |
| 3 | `Features/Members/GetMembers/GetMembersHandler.cs:17` | Major | CQRS violations | `members.GetAllAsync(...)` loads every member and then searches, sorts and pages in memory (L04 §3, L05 §4). | Add `IMemberRepository.SearchAsync(search, skip, take)` that filters, sorts and pages in SQL with `AsNoTracking()` (or a `DbContext` projection, the L05 read side). Fix in the `cqrs` skill and regenerate. |

## CampusMarket

Reviewed on 2026-10-25 at commit `29a7dd5` (classmate's repository: https://github.com/ioana-onut/CampusMarket.git).

**Summary:** 0 findings (0 Critical, 0 Major, 0 Minor) in CampusMarket at 29a7dd5. No issues found.
