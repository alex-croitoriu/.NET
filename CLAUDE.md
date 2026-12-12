# CampusMarket

A second-hand marketplace for students. Read this file first in every session; it is shared by everyone who works on the repo with Claude, so its rules apply to all of us.

## Layout

| Path | What |
| --- | --- |
| `Features/`, `Domain/`, `Infrastructure/`, `Program.cs` | ASP.NET Core 10 API, vertical slices (CQRS handlers, `Result`, one `ToProblem()` mapping, JWT auth, EF Core + SQLite) |
| `tests/` | `CampusMarket.UnitTests` (100% coverage of Domain + handlers, enforced) and `CampusMarket.IntegrationTests` (HTTP + SQLite) |
| `web/` | React client, with Vitest tests next to the code. **Its own rules are in [`web/CLAUDE.md`](web/CLAUDE.md).** |
| `.claude/skills/` | Project skills (see below) |

## Frontend work (anything under `web/`)

1. **Read `web/CLAUDE.md` completely before changing anything in `web/`**, even for a "small" change. It fixes the stack, folder structure and import rules, theme tokens, fonts, squircle surfaces, motion presets, canonical Tailwind classes, data fetching, auth and page patterns. Everything must look and behave like the existing pages.
2. **For any UI work, use both design skills:** `frontend-design` (plugin, enabled for this project in `.claude/settings.json`) and `emil-design-eng` (in `.claude/skills/`). If `frontend-design` isn't available, ask the user to accept the plugin prompt or run `/plugin install frontend-design@claude-code-plugins`. Don't proceed without it on design work.
3. **Check new components against `/styleguide`** (`web/src/features/styleguide`): reuse what's there. A new pattern gets added to the styleguide in the same change.
4. **Finish with `npm run check` in `web/`** (typecheck, oxlint import and boundary rules, canonical Tailwind classes). A Stop hook (`.claude/hooks/check-web.mjs`) runs it automatically when `web/` has uncommitted changes, and sends failures back for fixing.

## Backend work

- Follow the existing slice pattern in `Features/<Feature>/<UseCase>/`: endpoint, command/query, handler returning `Result`, `TypedResults`, errors only through `ToProblem()`.
- Use the matching project skill: `cqrs` (new or reshaped use cases), `efcore-sqlite-repositories` (persistence), `unit-testing`, `integration-testing`, and `code-review-c` (review).
- **Every endpoint documents itself for Swagger** (`/swagger`, Development): `.WithSummary(...)`, `.WithDescription(...)`, and one `.ProducesProblem(status)` per error status its handler can return through `ToProblem()`; describe query parameters with `[Description]`. The 401 and lock for protected routes come from `Infrastructure/OpenApi` automatically. Enforced by `tests/CampusMarket.IntegrationTests/OpenApi/OpenApiDocumentTests.cs` (anonymous routes are listed there).
- New behaviour gets unit and integration tests in the same change. `dotnet test tests/CampusMarket.UnitTests` fails below 100% coverage of Domain + handlers.
- **After changing an endpoint, request or response:** run the API (`dotnet run`, Development) and `npm run gen:api` in `web/`, then fix the type errors it surfaces. Commit the regenerated client.
- **Every error response is ProblemDetails.** Business failures go through `ToProblem()`; never `throw` for them and never catch a generic exception in a handler or endpoint. Unexpected exceptions are left to `Infrastructure/ErrorHandling/GlobalExceptionHandler` (500, fixed title, exception only logged): never put an exception message or stack trace in a response. Enforced by `tests/CampusMarket.IntegrationTests/ErrorHandling/ErrorHandlingTests.cs` and the problem-details checks in `OpenApiDocumentTests` and the Postman collection.
- **Rate limiting** lives in `Infrastructure/RateLimiting` (limits in the `RateLimiting` section of `appsettings.json`, policy names in `Features/Common/RateLimitPolicies.cs`); an endpoint opts in with `.RequireRateLimiting(...)` and documents `.ProducesProblem(429)`. Rejections are ProblemDetails with `Retry-After`. `POST /auth/login` allows 5 attempts per IP per minute, so to run the Postman collection locally start the API with `RateLimiting__Login__PermitLimit=10`, as CI does.
- **Google sign-in** (`POST /api/v1/auth/google`): the client sends a Google ID token; `Infrastructure/Authentication/GoogleIdTokenValidator` checks it against Google's keys and `Google:ClientId` and the API answers with its own JWT. Members are matched by Google `sub`, never linked to an existing email (409). `Google:ClientId` is per machine (user secrets or `Google__ClientId`); empty means the endpoint answers 503. Tests use `FakeGoogleIdTokenValidator`, never Google.
- Secrets (the JWT signing key) live in user secrets, never in the repo.

## Commands

```bash
dotnet build
dotnet test tests/CampusMarket.UnitTests
dotnet test tests/CampusMarket.IntegrationTests
dotnet run                      # API on http://localhost:5080, Swagger UI at /swagger, OpenAPI at /openapi/v1.json (Development)

cd web
npm install
npm run dev                     # http://localhost:5173, /api proxied to the API
npm run gen:api                 # regenerate the API client (API must be running)
npm run check                   # typecheck + lint + Tailwind classes (required before finishing)
npm test                        # Vitest unit and component tests (see web/CLAUDE.md, Tests)
npm run test:e2e                # Playwright end-to-end tests; starts its own API (:5081) and dev server (:5174)
npm run lint:tailwind:fix       # rewrite non-canonical Tailwind classes
```

## CI

`.github/workflows/ci.yml` runs on every push and PR to `master` and `dev`; branch protection requires only the `ci-ok` check.

- **backend:** builds the API, both test projects and `tools/CampusMarket.PriceTrainer` with `-warnaserror` (keep the build warning-free), then runs unit tests (100% coverage gate) and integration tests.
- **frontend:** `npm ci`, `npm run check`, `npm run build` in `web/`.
- **api-contract:** starts the API (Development, fresh SQLite, throwaway JWT key), then fails if `npm run gen:api` changes `web/src/shared/api/generated` (so always commit the regenerated client), and runs `CampusMarket.postman_collection.json` with the Postman CLI. A change to an endpoint's behaviour must keep the collection green, or update it in the same change.

## Keeping these rules current

The rules live in the repo, not in anyone's personal memory or `~/.claude` settings, so every collaborator's session gets the same ones.

- **When the user corrects how something should be done** (a pattern, a visual rule, a naming convention), or a new convention is agreed, update the relevant file in the same change: `web/CLAUDE.md` for frontend, this file for repo-wide or backend rules. Say in your reply which rule you added or changed.
- **Prefer a check over a sentence.** If a rule can be enforced mechanically (oxlint rule, `lint-tailwind.mjs`, a test), add the check and mention it in the docs.
- Don't save project conventions only to personal memory: collaborators would never see them.
