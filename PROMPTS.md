# PROMPTS.md

## Skill 2: efcore-sqlite-repositories

### Run 1
- Prompt: "Use the efcore-sqlite-repositories skill to replace the in-memory repositories with EF Core + SQLite."
- Skill: efcore-sqlite-repositories (v1)
- Result: Generated the 7 files in Infrastructure/Persistence/, deleted the two InMemory repositories, updated Program.cs, .gitignore and the .csproj. dotnet build: 0 warnings, 0 errors. Nothing changed under Features/ or Domain/. Smoke test (create, publish, update, get, restart, delete) passed. Problem: the skill told Claude to try ComplexProperty for Money first. The app crashed at startup with "Cannot bind 'askingPrice' in Listing(...)", so Claude fell back to a single-column ValueConverter. The run took about 4 minutes.
- Skill change: none yet (candidate for v2: tell Claude to use the ValueConverter for Money directly, without trying ComplexProperty first).
