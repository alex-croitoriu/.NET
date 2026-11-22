# Code review

## CampusMarket

Reviewed on 2026-10-25 at commit `29a7dd5` (classmate's repository: https://github.com/ioana-onut/CampusMarket.git).

**Summary:** 0 findings (0 Critical, 0 Major, 0 Minor) in CampusMarket at 29a7dd5. No issues found.

## .NET

Reviewed on 2026-11-22 at commit `5f20150` (own repository).

**Summary:** 3 findings (0 Critical, 0 Major, 3 Minor) in .NET at 5f20150.

| # | File:Line | Severity | Category | Problem | Proposed fix |
|:---:|:---|:---:|:---|:---|:---|
| 1 | `Features/Listings/GetListings/GetListingsHandler.cs:20` | Minor | CQRS violations | `listings.GetAllAsync(cancellationToken)` loads every listing (with its reservations, through `AutoInclude`) and then filters by category, status and price, sorts and pages in memory, so every request reads the whole table (L05). | Add `IListingRepository.SearchAsync(category, status, minPrice, maxPrice, sort, skip, take)` that filters, sorts and pages in SQL with `AsNoTracking()` (or a `DbContext` projection), plus a `DateTimeOffset` converter so `OrderBy(CreatedAt)` runs on SQLite. Fix in the `cqrs` skill and regenerate. |
| 2 | `Features/Members/DeleteMember/DeleteMemberHandler.cs:20` | Minor | CQRS violations | `listings.GetAllAsync(cancellationToken)` loads every listing in the database only to check whether this one member still sells something (L05). | Add `IListingRepository.HasListingsBySellerAsync(Guid sellerId, CancellationToken)` (an `AnyAsync` in SQL) and change `Member.CheckCanBeDeleted` to take that `bool`. Fix in the `cqrs` skill and regenerate. |
| 3 | `Features/Members/GetMembers/GetMembersHandler.cs:17` | Minor | CQRS violations | `members.GetAllAsync(cancellationToken)` loads every member and then searches, sorts and pages in memory (L05). | Add `IMemberRepository.SearchAsync(search, skip, take)` that filters, sorts and pages in SQL with `AsNoTracking()`. Fix in the `cqrs` skill and regenerate. |
