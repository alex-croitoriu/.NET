# Code review

## .NET

Reviewed on 2026-10-25 at commit `b91b871` (own repository).

**Summary:** 4 findings (4 Critical, 0 Major, 0 Minor) in .NET at b91b871.

| # | File:Line | Severity | Category | Problem | Proposed fix |
|:---:|:---|:---:|:---|:---|:---|
| 1 | `tests/CampusMarket.UnitTests/Features/Listings/CreateListing/CreateListingRequestTests.cs:16` | Critical | Test quality | `Given_Values_When_CreatingRequest_Then_PropertiesExposeThem` only asserts that the positional record `CreateListingRequest` returns the constructor arguments just arranged, so it cannot fail and checks no behavior; it exists only to cover getters that unit tests never read, which inflates the 100% coverage figure. | Delete the test file, add `[CampusMarket]CampusMarket.Features.*Request` to `<Exclude>` in `CampusMarket.UnitTests.csproj`, and list it in `COVERAGE.md` as "HTTP request DTOs, read only by endpoints; covered by the integration tests". Fix in the `unit-testing` skill and regenerate. |
| 2 | `tests/CampusMarket.UnitTests/Features/Listings/UpdateListing/UpdateListingRequestTests.cs:14` | Critical | Test quality | `Given_Values_When_CreatingRequest_Then_PropertiesExposeThem` only asserts that `UpdateListingRequest` returns the values passed to its constructor, so it cannot fail and only pads coverage. | Delete the test file and rely on the `*Request` coverage exclusion described in row 1 (documented in `COVERAGE.md`). Fix in the `unit-testing` skill and regenerate. |
| 3 | `tests/CampusMarket.UnitTests/Features/Members/CreateMember/CreateMemberRequestTests.cs:12` | Critical | Test quality | `Given_Values_When_CreatingRequest_Then_PropertiesExposeThem` only asserts that `CreateMemberRequest` returns the values passed to its constructor, so it cannot fail and only pads coverage. | Delete the test file and rely on the `*Request` coverage exclusion described in row 1 (documented in `COVERAGE.md`). Fix in the `unit-testing` skill and regenerate. |
| 4 | `tests/CampusMarket.UnitTests/Features/Members/UpdateMember/UpdateMemberRequestTests.cs:12` | Critical | Test quality | `Given_Values_When_CreatingRequest_Then_PropertiesExposeThem` only asserts that `UpdateMemberRequest` returns the values passed to its constructor, so it cannot fail and only pads coverage. | Delete the test file and rely on the `*Request` coverage exclusion described in row 1 (documented in `COVERAGE.md`). Fix in the `unit-testing` skill and regenerate. |

## CampusMarket

Reviewed on 2026-10-25 at commit `29a7dd5` (classmate's repository: https://github.com/ioana-onut/CampusMarket.git).

**Summary:** 0 findings (0 Critical, 0 Major, 0 Minor) in CampusMarket at 29a7dd5. No issues found.
