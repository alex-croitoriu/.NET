# PROMPTS.md

## 1. Write the cqrs skill and refactor the slices into commands/queries
- **Prompt:** "edit <.claude/skills/cqrs/SKILL.md> and add the skill (prompt you need for cqrs specs) required and all you should need to follow the requirements from <Assignment2.docx.md>. Do this only for cqrs skill" / "/cqrs" / "/cqrs" / "rewrite cqrs skill for the new code" / "/cqrs"
- **Skill used:** cqrs
- **Result:** First /cqrs run refactored the old sync codebase (build + checks passed). After the repo was replaced by a tree with async repositories, `Create` factories and `/api/v1` versioning, the second /cqrs run was stopped because the skill no longer matched; the rewritten skill's run produced 7 commands, 4 queries, 11 async handlers, Result type and DI registration with 0 warnings, all 10 checks passing and the HTTP test OK (publish/delete conflicts now 409, 404 now has a ProblemDetails body).
- **Skill change / why:** none

## 2. Write the efcore-sqlite-repositories skill
### Run 1
- Prompt: "Use the efcore-sqlite-repositories skill to replace the in-memory repositories with EF Core + SQLite."
- Skill: efcore-sqlite-repositories (v1)
- Result: Generated the 7 files in Infrastructure/Persistence/, deleted the two InMemory repositories, updated Program.cs, .gitignore and the .csproj. dotnet build: 0 warnings, 0 errors. Nothing changed under Features/ or Domain/. Smoke test (create, publish, update, get, restart, delete) passed. Problem: the skill told Claude to try ComplexProperty for Money first. The app crashed at startup with "Cannot bind 'askingPrice' in Listing(...)", so Claude fell back to a single-column ValueConverter. The run took about 4 minutes.
- Skill change: after this run I changed the skill to v2: Money must use a single-column ValueConverter directly (no ComplexProperty or OwnsOne, because EF cannot bind a value object to the Listing constructor), and ReservationConfiguration must call ToTable("Reservations") so the table names are plural like Listings and Members.

### Run 2
- Prompt: "Use the efcore-sqlite-repositories skill to replace the in-memory repositories with EF Core + SQLite." (same prompt, new session, run after reverting the run 1 code)
- Skill: efcore-sqlite-repositories (v2)
- Result: Same 7 files in Infrastructure/Persistence/, same 3 modified files, same 2 deleted files. dotnet build: 0 warnings, 0 errors. Nothing changed under Features/ or Domain/. Smoke test passed (create, publish, update, get, restart, delete, get returns 404) and the app log had no exceptions. Money is stored as a single "amount|currency" column from the start, with no ComplexProperty attempt and no startup crash. The table is now named Reservations.
- Before and after: run 1 (skill v1) took about 4 min 4 s and went through a failed ComplexProperty attempt that crashed the app at startup. Run 2 (skill v2) took 2 min 58 s with no failed attempt and uniform table names. This is one run each, so the time difference is only indicative.
- Note: during the smoke test Claude's own first test request used an invalid category value and failed, then passed after it fixed the request. That was a mistake in its test script, not in the generated code.

## 3. Generate the unit-test project with the unit-testing skill
- **Prompt:** "/unit-testing"
- **Skill used:** unit-testing
- **Result:** Created tests/CampusMarket.UnitTests (hand-written fakes, FakeClock, Build helpers, 160 test methods / 190 test cases, all green twice), COVERAGE.md, coverage/ report, .config/dotnet-tools.json and the README section; only the tests/** ItemGroup was added to CampusMarket.csproj. Coverage: 100% line, 99.3% branch, 100% method (the one unreachable branch is Listing.cs:168). The first run was at 93.7% line because multi-line Request/Response record getters were never read, so 4 extra *RequestTests were added and the record assertions switched to BeEquivalentTo. Other deviations: the tool manifest was created at the root and had to be moved to .config/, the two "already exists" Conflict messages are checked with a regex because they contain a generated GUID, and the free ReportGenerator does not show method coverage.
- **Skill change / why:** none

## 4. Write the integration-testing skill and generate the integration tests
- **Prompt:** "/integration-testing"
- **Skill used:** integration-testing
- **Result:** Created tests/CampusMarket.IntegrationTests (factory, base class, 11 test classes, 22 tests) and added the DefaultItemExcludes line to CampusMarket.csproj; 22/22 passed twice, root build 0 warnings, no API bugs found.
- **Skill change / why:** none

## 5. Write the code-review skill and review the own repo & colleague repo

Our project
- **Prompt:** "/code-review-c"
- **Skill used:** code-review-c
- **Result:** The /code-review-c run created REVIEW.md with 4 Critical Test quality findings (the 4 *RequestTests only assert record constructor values to pad coverage) and changed no code.
- **Skill change / why:** none


Another project
- **Prompt:** "/code-review-c ../CampusMarket"
- **Skill used:** code-review-c
- **Result:** Appended a "CampusMarket" section (commit 29a7dd5) to REVIEW.md with 0 findings ("No issues found"); SaveChangesCount asserts and the unique favorites index were not reported because the classmate's own skills allow them. A real page-overflow bug in GetListingsHandler/GetMembersHandler (`(Page - 1) * PageSize`) was left out because it fits none of the six categories. No code changed in either repo.
- **Skill change / why:** none

## 6. Implement Part A (SuggestPrice endpoint) and review the repo
- **Prompt:** "Citește C:\Users\PC\Downloads\SKILL.md și urmează-l pas cu pas ca să implementezi partea A." then "/code-review-c"
- **Skill used:** code-review-c (the price-suggestion-endpoint SKILL.md was read as a file and followed, not loaded through the Skill tool)
- **Result:** Created the SuggestPrice slice, the IPricePredictor contract, UnavailablePricePredictor with a temporary Program.cs registration, unit and integration tests and the regenerated web client; all tests pass with 100% coverage. The skill's `const decimal MinimumPrice` had to become `static readonly` to reach 100% coverage. Not committed yet. The review replaced the ".NET" section of REVIEW.md with 13 findings (9 Major, 4 Minor), including missing DB-state asserts in the new SuggestPriceTests.
- **Skill change / why:** none
