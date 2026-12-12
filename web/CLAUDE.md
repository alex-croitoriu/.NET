# CampusMarket web

React client for the CampusMarket API (the .NET project at the repo root). Read this before changing anything in `web/`. It's shared by every collaborator's Claude session, so these rules are the project's rules. Repo-wide rules are in [`../CLAUDE.md`](../CLAUDE.md).

## Fixed stack

Don't add alternatives to these. Ask first if something seems missing.

| Concern | Use |
| --- | --- |
| UI | React 19 + TypeScript, Vite |
| Styling | Tailwind CSS v4 (CSS-first config in `src/index.css`, no `tailwind.config`) |
| Components | shadcn/ui (Radix), installed into `src/shared/ui` |
| Animation | `motion` (`motion/react`), only through `src/shared/lib/motion.ts` |
| HTTP | axios, one instance in `src/shared/api/http.ts` |
| API client | orval-generated axios functions and TanStack Query hooks in `src/shared/api/generated` |
| Server state | TanStack Query |
| Routing | React Router (data router, `src/app/router.tsx`) |
| Toasts | sonner, through `src/shared/ui/sonner.tsx` |
| Tests | Vitest + React Testing Library (jsdom), helpers in `src/test`; Playwright for end-to-end tests in `e2e/` (see Tests) |

## Commands

```bash
npm run dev        # http://localhost:5173, proxies /api → http://localhost:5080 (override with API_URL)
npm run gen:api    # regenerate src/shared/api/generated from the running API's OpenAPI document
npm run check      # typecheck + lint + lint:tailwind: run before finishing any change (see below)
npm run lint       # oxlint, including the import-boundary rules below (warnings fail)
npm run lint:tailwind      # fails on non-canonical Tailwind classes; lint:tailwind:fix rewrites them
npm run typecheck
npm run build
npm test           # Vitest, once (npm run test:watch to re-run on save)
npm run test:e2e   # Playwright; starts its own API and dev server (see Tests). First time: npx playwright install chromium
```

**`npm run check` must pass before a change is done.** A Claude Code Stop hook (`../.claude/hooks/check-web.mjs`, configured in `../.claude/settings.json`) runs it automatically whenever `web/` has uncommitted changes, and hands failures back to Claude to fix.

`tsconfig.node.json` lists `vite.config.ts`, `playwright.config.ts` and each file in `e2e/` under `"files"`, not `"include"` (add new e2e files there): TypeScript 7 resolves `include` by listing the folder, and while OneDrive syncs `web/` that listing can come back empty (`TS18003: No inputs were found`). Name single files in `"files"`.

`gen:api` reads `http://localhost:5080/openapi/v1.json`, which the API serves in Development only. Start the API first (`dotnet run` from the repo root), or point at another instance with `OPENAPI_URL=… npm run gen:api`.

**Run `gen:api` after every backend change to an endpoint, request or response**, then fix the type errors it surfaces. Commit the generated files. Never edit them by hand.

## Folder structure

The layout mirrors the backend's `Features/` folder: one vertical slice per feature.

```
src/
  app/                      router.tsx, providers.tsx, query-client.ts, layout/ (shell, header, auth redirect)
  features/<feature>/
    components/             components used only by this feature
    pages/                  route components
    hooks/                  (optional) feature hooks
    routes.tsx              RouteObject[] for this feature
    index.ts                the feature's public API: the only file other code may import
  shared/
    ui/                     shadcn components (button, card, input, label, dialog, dropdown-menu, tabs, sonner, skeleton, badge)
                            + reveal.tsx (PageTransition, Reveal, RevealGroup, ContentSwap), field.tsx (Field), empty-state.tsx (EmptyState)
    lib/                    utils (cn), motion presets, theme, auth token, formatters
    api/                    http.ts (axios + orval mutator), problem.ts, generated/
  test/                     setup.ts, render.tsx (renderWithProviders), fake-api.ts (fakeApi): test helpers only
```

Current features:
- `landing`: the home page at `/`, full-bleed.
- `listings`: browse with text search (`?q=`, see below) and category tabs (each card swipes through the listing's photos), a page per listing at `/listings/:id` (photo gallery, all details, reserve; the seller gets Edit and, for drafts, Publish), sell at `/listings/new` (publish or save as draft, with a price suggestion), edit at `/listings/:id/edit` (one `ListingForm` for both; the price suggestion too, for drafts and listings on sale), and the seller's own listings at `/my-listings` (tabs Drafts / On sale / Reserved / Sold from `GET /v1/members/{id}/listings`; Publish on drafts, `ConfirmSaleButton` on held listings, the buyer's name and email via `HoldNote`). Each row is a `MyListingRow`; what it shows comes from the pure `rowState` (`hooks/use-row-state.ts`: draft, active, loading, held, sold-to, sold, lapsed), and the tabs and the opening tab from `components/my-listings-tabs.ts` (`openingTab`). `/drafts` redirects to its Drafts tab. **A lapsed hold counts as ended everywhere:** the server releases an expired hold lazily, so an "Active" reservation past `expiresAt` has already ended and a "Reserved" listing without a running hold can be reserved again. In `features/listings`, apply it only through `components/holds.ts` (`isHoldRunning`, `runningHold`, `effectiveStatus`), never with a hand-written date comparison (My reservations, in `members`, checks its own items the same way). Edit listing decides what to show with the pure `editGate` (editable, not yours, locked when reserved or sold, not found, failed) and words a failed save with `saveErrorMessage`, which says when the details already saved (`components/edit-listing.ts`). **Buyer names and emails appear only in the seller's views** (`useBuyer`, `GET /v1/members/{id}`), never on the public listing page, where other visitors see "Another student".
- `members`: sign in, register, my reservations, session, `ProtectedRoute` and `UserMenu`.
- `styleguide`.

**Page width:** routes render inside a centred `max-w-6xl` container. A route that needs the full viewport width (backgrounds, bands) sets `handle: { fullBleed: true } satisfies RouteHandle` (`src/shared/lib/route-handle.ts`) and gives each of its sections its own `mx-auto max-w-6xl px-4 sm:px-6`.

### Import rules (enforced by `npm run lint`)

- Code outside a feature imports it **only through its `index.ts`**: `import { UserMenu } from '@/features/members'`. Deep imports like `@/features/members/components/...` are lint errors.
- Inside a feature, use **relative imports** (`./components/X`, `../hooks/use-session`).
- `shared/` never imports from `features/` or `app/`.
- `app/` composes features (via their `index.ts`) and `shared/`.
- Only `src/shared/api/**` and `src/test/**` (the fake API) may import `axios`. `fetch` is banned everywhere.
- `src/test/` never imports from `features/` or `app/`.

To add a feature, create `src/features/<name>/` with the folders above, export its routes from `index.ts`, and spread them into `src/app/router.tsx`. Name it after the backend feature it talks to.

## Styling rules

- **Theme tokens only.** Colours, radii, shadows, fonts and tracking come from the tokens in `src/index.css`: `bg-primary`, `text-muted-foreground`, `border-border`, `rounded-lg`, `shadow-sm`, `font-display`, etc. No hex, rgb or oklch values and no arbitrary colours (`bg-[#…]`) in components. To change the look, edit the tokens.
- **Canonical Tailwind classes.** Prefer the canonical form of each class: scale values (`size-104`, not `size-[26rem]`; `min-w-32`, not `min-w-[8rem]`), fractions (`aspect-4/3`), named utilities (`scrollbar-none`, not `[scrollbar-width:none]`), bare variants (`data-disabled:`, `supports-backdrop-filter:`) and the CSS-variable shorthand (`h-(--radix-select-trigger-height)`, not `h-[var(--…)]`). Use arbitrary values `[...]` only when no scale value exists (`text-[0.6875rem]`, `leading-[1.02]`, `w-[200%]`, `top-[50%]`). Enforced by `npm run lint:tailwind` (`scripts/lint-tailwind.mjs`, the same canonicalization as Tailwind IntelliSense's `suggestCanonicalClasses`); `npm run lint:tailwind:fix` rewrites violations.
- Fonts are loaded by the `@import` at the top of `src/index.css` and nowhere else. To change a font, edit that import and `--font-*` there.
- **No Tailwind directives in `index.css` comments.** Write "inline theme block", not "`@theme inline`" (same for `@utility`, `@apply`, `@custom-variant`…). The Tailwind VS Code extension parses them as real at-rules and reports a false "at-rule or selector expected" further down the file. Enforced by `npm run lint:tailwind`.
- **Type:** Outfit (`font-display`) for page, section and card headings and for prices. It defaults to weight 500 and tracking -0.02em. Figtree (`font-sans`, the default) is for everything else: body, labels, buttons, inputs. DM Mono (`font-mono`) is only for codes and emails in help text. Don't use `font-serif` (Georgia, kept from the theme). Use sentence case and no all-caps labels.
- Prices use `tabular`. Neither Figtree nor Outfit has tabular figures, so it's a no-op today; keep it so a future font with them aligns automatically.
- **Squircle surfaces.** Every new rounded surface (cards, buttons, inputs, popovers, dialogs, badges, panels) gets the `squircle` utility next to its `rounded-*` class. Never put it on `rounded-full` elements (avatars, dots, pills). It applies `corner-shape: squircle` and scales the radius, only where the browser supports it.
- **Bands and waves.** Alternate sections use `bg-band` (`--band`, the secondary colour mixed into the background, defined for both themes). Edges between sections are `<WaveDivider>` (`src/shared/ui/wave.tsx`), painted with the colour of the section they lead into (`text-band` going in, `<WaveDivider flip className="text-band">` coming out). Decorative waves are `<WaveLayer>` with a token colour at low opacity (`text-secondary/15`, `text-accent/70`). The front layer is `text-background`, so the hills sink into the next section. Anchor layers to the bottom of their section.
- **Images.** Every `<img>` has `width`, `height` and `alt`. Use `loading="lazy"` except for the largest image above the fold (the hero gets `fetchPriority="high"`). Put images inside a `squircle rounded-*` container with `overflow-hidden` and use `object-cover` (plus `object-left` etc. when the subject isn't centred). Illustrations with a light background baked in get `dark:brightness-90`. Feature images live in `src/features/<feature>/assets/` and are imported, never referenced by URL string.
- **The scrollbar's space is always reserved** (`scrollbar-gutter: stable` on `html`, in `index.css`), so the header and content don't jump sideways between short pages and long ones (the landing page). Keep it.
- Dark mode is the `.dark` class on `<html>`, set by `ThemeProvider` (`src/shared/lib/theme.tsx`). `.light` re-scopes a subtree back to light (used by `/styleguide`); never put it on `<html>`.

## Components

- **UI components come only from `src/shared/ui`.** Add new primitives with `npx shadcn@latest add <name>`. They install into `src/shared/ui` (see `components.json`). Afterwards, check that the generated imports use `@/shared/lib/utils`, add `squircle` to rounded surfaces, switch generated classes to their canonical forms (shadcn still emits `data-[disabled]:`, `min-w-[8rem]` and similar), and use the motion/timing rules below.
- Features compose these primitives. Don't restyle a primitive from a feature with one-off classes when a variant belongs in the primitive itself.
- **Header** (`src/app/layout/AppHeader.tsx`): a floating, frosted squircle bar (`bg-muted/80 backdrop-blur-md`) that gets a shadow once the page scrolls (`data-scrolled`). The active nav tab sits on a lighter pill that slides between tabs (`layoutId="nav-indicator"`, `spring.snappy`); inactive tabs lighten on hover. Buttons on the bar use `<Button variant="toolbar">`, and a button on a primary-coloured surface uses `variant="inverse"` (CTA band).
- **Tab bars never scroll sideways.** On phones, `<TabsList wrap className="grid-cols-2">` turns the bar into rows inside the same pill (pick columns so the longest label fits at 360px); the header's nav tabs share the row's width and use a `short` label where needed. Don't put tabs, pills or anything with a shadow inside an `overflow-x-auto` box: it clips the shadow into a hard edge.
- **Photos** use `<PhotoCarousel>` (`src/shared/ui/photo-carousel.tsx`): a CSS scroll-snap strip (native swipe and trackpad scroll), arrows with `variant="overlay"`, position dots, and optionally a counter and thumbnails. On cards, arrows appear on hover or focus with a fine pointer (touch swipes) and every photo links to the listing; on the listing page they're always shown. `GET /v1/listings` only carries `coverPhotoUrl`, so `ListingCardPhotos` loads the full set (`GET /v1/listings/{id}`, the detail page's own query) when the card nears the viewport. A listing without photos shows `NoPhoto` (its category's icon) so cards keep one shape. Inside the file, `useCarousel` owns the scroll state (the strip's position is the shown photo) and `Slide`, `CarouselArrows`, `CarouselPosition` and `CarouselThumbnails` render it; `photo-carousel.test.tsx` covers the behaviour. Photo URLs from the API (`/api/v1/listings/{id}/photos/{photoId}`) go straight into `src`.
- **Adding and removing photos** happens in the listing form's Photos field (`PhotoPicker` + `usePhotoDrafts`, `features/listings`), on Sell something and Edit listing. Changes are staged and only sent when the page saves (`photos.save(listingId)`: removals first, then uploads in order, first photo = cover), so Cancel discards them. Files are checked against the API's limits before upload (JPEG/PNG/WebP, 5 MB, 5 photos). If an upload fails after a new listing was created, the page continues on that listing's edit page instead of retrying, so no duplicate listing is created.
- **Empty, missing and failed content** uses `<EmptyState icon title description actions>` (`src/shared/ui/empty-state.tsx`) inside a `<Reveal>`: an empty list, no search results, a listing that doesn't exist or didn't load. It says what happened and offers the next step (buttons go in `actions`, without their own margin). Error cards skip the icon; when the card is the page's only content, use `titleAs="h1"`. Don't rebuild the card by hand.
- Add every new component, variant and state to `/styleguide` (`src/features/styleguide`).
- **Keep functions small (enforced by `npm run lint`):** cyclomatic `complexity` at most 15 and `max-lines-per-function` at most 100 (blank lines and comments not counted). When a component grows, move its decisions into a pure function with unit tests that returns a named state (`rowState`, `editGate`, `suggestionStatus`, `resultsView`) and render each state in a small subcomponent with early returns or a `switch`, instead of nested ternaries in JSX. Lint can't measure how deeply branches nest, so keep that flat too. Exempt: `StyleguideSections` (a catalogue, long by design), the shadcn `Button` and tests.

### Every interactive element has all of these states

| State | How |
| --- | --- |
| hover | Tailwind `hover:` (only applies on devices that can hover) |
| focus | `focus-visible:ring-[3px] focus-visible:ring-ring/50` (+ `border-ring` on bordered controls) |
| active | `pressShrink` / `liftAndPress` from motion presets, or an `active:` colour |
| disabled | `disabled:` / `data-[disabled]:` → `opacity-50`, no pointer events, no motion |
| mobile | `pointer-coarse:` sizes for ≥ 40–44px touch targets, `touch-manipulation`, inputs at `text-base` on mobile (prevents iOS zoom), layouts that work at 360px wide |

Async actions show a spinner with `<Button loading>` (it disables the button and sets `aria-busy`), and the label changes to the ongoing form ("Reserving…"). Clickable cards use `<Card interactive>` and need keyboard support (Enter/Space) when they aren't links. A card that opens a page **and** has its own buttons (`ListingCard`) can't be wrapped in a link: give the card `relative`, stretch the title's link over it (`after:absolute after:inset-0 after:content-['']`, `outline-none` since the card shows the focus ring), and wrap each button in `relative z-10` (see `/styleguide`, Cards).

**Field validation** (see `RegisterPage`, `ListingForm` and `Field` in `src/shared/ui/field.tsx`): put the message under the field via `<Field error>` and set `aria-invalid` and `aria-describedby="<id>-error"` on the control. Show it only after the user leaves the field or submits, never on the first keystroke, then update it live until it's fixed. A submit that fails client-side validation doesn't call the API; it focuses the first invalid field. Server errors (ProblemDetails) go in the form-level alert, not under a field. Forms that validate themselves set `noValidate`, so browser bubbles don't run before your own messages. The listing form keeps its values and these rules in `useListingForm` (`features/listings/hooks/use-listing-form.ts`, `validate` mirrors `Listing.SetDetails`); `ListingForm` only lays the fields out.

**Several submit buttons** (Publish listing / Save as draft): each is `type="submit" name="intent" value="…"`, read from `event.nativeEvent.submitter`. Put the main action first in the DOM, so Enter triggers it, and lay the footer out with `flex-col sm:flex-row-reverse sm:justify-start` (Cancel last, `sm:mr-auto`). Only the button that was pressed shows `loading`; the others are `disabled` meanwhile.

## Motion

### Pages and content blocks

- **Every new page uses `<PageTransition>`** (from `@/shared/ui/reveal`) as its outermost element. It staggers its direct children about 60 ms apart. Children after the 6th arrive together, so long pages never make people wait.
- **Every content block on a page uses `<Reveal>`**: the page header, a card, a form, a section, each list item. Reveal enters with `blurIn` (opacity 0 → 1, blur 10px → 0, y 8 → 0, scale 0.98 → 1, on a spring).
- **Lists and grids use `<RevealGroup>`** with a `<Reveal as="li">` per item, so the items cascade. The group itself doesn't animate.
- **Data that loads uses `<ContentSwap loading skeleton>`.** The skeleton fades out (150 ms) while the content blurs in over it, with no hard swap. Content that is already cached on mount takes part in the page entrance instead.
- **Below the fold, reveal on scroll.** Sections use `<RevealGroup inView>` (and `<ContentSwap inView>` for data). They run once, when a quarter is visible (`inViewOnce`). Items that should arrive one at a time as you scroll (timeline steps) use `<Reveal inView viewport={inViewStep}>`.
- **Scroll-linked motion** uses `useScroll` + `useTransform` on transform or opacity only (hero image scale, headline fade, timeline rail `scaleY`).
  - Background parallax goes through `useParallax(scrollY, distance)`: 35% intensity under 640 px, off with reduced motion.
  - Ambient drift goes through `drift(seconds)`, 20–30 s, linear, off with reduced motion (`<WaveLayer>` already does this).
- **A page that is leaving must never navigate.** While it fades out it still renders, and when the URL has just changed it can still render once against the old route (for example, right after "Log out"). Guard every render-time `<Navigate>` with `useIsCurrentPage()` (`src/shared/lib/use-is-current-page.ts`; see `ProtectedRoute` and `LoginPage`). When an action both navigates and changes auth state, navigate first.
- Route changes are handled once in `src/app/layout/AppLayout.tsx`. `AnimatePresence mode="wait"` is keyed by pathname: the old page fades out in 150 ms (opacity only), then the new page's `<PageTransition>` runs. Search-param changes (tabs, pagination) don't trigger it.
- Things that change tens of times a session don't get an entrance. For example, cards that appear after switching a category tab or page show with `<Reveal initial={false}>` (see `ListingsPage`).

### Performance

- Animate only `transform`, `opacity` and `filter`.
- `filter` (blur) goes only on individual cards and sections. Never put it on the page container or on anything taller than the viewport; use `<Reveal blur={false}>` there (fade only, see the styleguide panes). Never nest a blurring `<Reveal>` inside another blurring `<Reveal>`.
- `blurIn` removes the filter when it finishes (`transitionEnd: { filter: 'none' }`). Don't leave `blur(0px)` on resting elements.

### Rules

- **Animations come only from `src/shared/lib/motion.ts`**: `blurIn`, `fadeIn`, `staggerChildren`, `pageFrame`, `fadeUp` (small inline elements such as an error message), `spring.*`, `hoverLift`, `pressShrink`, `liftAndPress`, `ease`, `duration`. Prefer the components in `shared/ui/reveal.tsx` over using these variants directly. Never inline durations, curves or springs. CSS transitions use `ease-out` / `ease-in-out` (overridden in `index.css` with the same curves) and `duration-150`–`duration-200`.
- Follow the emil-design-eng rules:
  - Use ease-out to enter and exit, and never ease-in.
  - Keep feedback under 300 ms. Exits (150 ms) are faster than entrances (~400 ms spring).
  - Press scale is 0.97. Nothing scales from 0.
  - Popovers scale from their trigger; modals stay centred.
  - Nothing animates on keyboard-driven or very frequent actions.
- **Reduced motion means opacity only.** `<MotionConfig reducedMotion="user">` drops transforms. Filter isn't a transform, so `<Reveal>` switches to `fadeIn` through `useRevealVariants()`. `index.css` neutralises the tw-animate zoom and slide. Anything that animates filter outside `<Reveal>` must use `useRevealVariants()` too.

## Data and API

- **All API access goes through the generated hooks** (`useGetListings`, `useReserveListing`, `useLogin`, …) in `src/shared/api/generated/<tag>/`. There is one file per backend feature tag (Auth, Listings, Members, Reservations), and operation names match the backend slices (`GetListingsEndpoint` → `getListings` / `useGetListings`). Don't write request code by hand.
- `http.ts` sets `baseURL: '/api'` and attaches `Authorization: Bearer <token>`. On a 401 for a request that carried a token, it clears the token, and `AuthRedirect` sends the user to `/login?redirect=…`.
- **Loading:** use skeletons shaped like the content they replace (see `ListingCardSkeleton`), swapped in and out with `<ContentSwap>`, not spinners on whole pages.
- **Errors:** query and mutation errors become a toast automatically (`src/app/query-client.ts`), using the ProblemDetails `detail` from the API. To show an error inline instead (forms), pass `meta: { errorToast: false }` and render it with `problemMessage(error)`.
- **Mutations:** default to pessimistic updates with a `loading` button, then invalidate the affected queries (see `ReserveButton`). Use an optimistic update only when the server can't reasonably reject the change (toggles, reordering). Then snapshot with `getQueryData`, update with `setQueryData` in `onMutate`, roll back in `onError`, and invalidate in `onSettled`.
- Retries cover network errors and 5xx only. 4xx errors are final.
- **Visibility is the API's job.** `GET /v1/listings` never returns drafts (not even to their seller) and, without `status`, returns Active, Reserved and Sold; don't add a client-side or `status` filter to hide drafts. Cards show each listing's status. A seller's drafts come only from `GET /v1/members/{id}/listings` (My listings).
- **Search** on `/listings` (`ListingSearch`) sends `search` to `GET /v1/listings`: every word must appear in the title or description, case and diacritics ignored, at most 100 characters (`maxLength`). The text lives in the URL as `?q=` (shareable, Back works, combines with `category`, resets `page`); it searches 300 ms after typing stops, at once on Enter, and Esc or × clears it. Keep previous results on screen while a search loads (`placeholderData`). The page's filters (`q`, `category`, `page`) are read and written only through `useListingFilters` (`features/listings/hooks/use-listing-filters.ts`): `readFilters` parses the URL, the pure `nextParams` applies a change (a new search or category resets the page; page 1 and "everything" leave their parameter out).
- **Price suggestion** (`PriceSuggestion`, `POST /v1/listings/price-suggestion`, signed-in only) appears under the Price field wherever the price can still change, and nowhere else: Sell something and drafts (`<ListingForm suggestPrice="new">`, "Not sure what to ask?") and listings on sale (`suggestPrice="on-sale"`, "Is the price right?"). Never for reserved or sold listings, which can't be edited. It's built from the form: category, condition, original price, and age in months from "Bought on" (`ageInMonths`, counted like the API); it stays disabled, saying what's missing, until both optional fields are filled. The result is shown in whole RON (range rounded outwards; "Likely up to …" when the low end is the API's 0.01 floor), "Use …" fills Price, and the seller always sets the final price. A suggestion for details the form no longer shows is marked out of date. `basis: ColdStart` gets our own plain-language caution (the API's `warning` names internal enum values); a 503 means the model isn't loaded, so say suggestions are unavailable and let the form carry on. Errors stay in the panel (`errorToast: false`). The logic lives in `usePriceSuggestion` (`features/listings/hooks/use-price-suggestion.ts`): the panel's state comes from the pure `suggestionStatus` (missing → unavailable → error → idle/ready/outdated), its sentence from `suggestionMessage`, the rounding from `roundSuggestion`; the component only renders. Change the behaviour there, with its unit tests.
- After creating, editing or publishing a listing, call `useRefreshListings()` (`features/listings/hooks`). It invalidates every query that shows listings (the public list, one listing, and the seller's own listings at `/v1/members/{id}/listings`), so nothing shows a stale draft or status.

## Auth

The API uses JWT bearer auth only (no cookies or refresh tokens):
- `POST /v1/auth/login` returns `{ accessToken, expiresAt }`, valid for 60 minutes.
- `GET /v1/auth/me` returns the signed-in member.
- Registration is `POST /v1/members`, which returns no token, so the client signs in right after.

The token lives in `localStorage` (`src/shared/lib/auth-token.ts`) and is cleared at `expiresAt`. Use `useSession()` / `useAuthToken()` from `@/features/members`. Wrap pages that need sign-in in the `ProtectedRoute` layout route.

## Tests

Unit and component tests use Vitest + React Testing Library in jsdom (`npm test`). They're not part of `npm run check`, so the Stop hook and CI don't run them yet: run `npm test` yourself before finishing a change that touches tested code.

- **Where:** next to the code, as `<file>.test.ts` or `<file>.test.tsx`, with relative imports like the code itself. Import `describe`, `it`, `expect` and `vi` from `vitest` (no globals).
- **Responses** come from the builders in `src/test/fixtures.ts` (`aListing`, `aMyListingItem`, `aReservation`, `aMember`, …): override only the fields the test is about. **Signed-in pages** call `signInAs(member)` (`src/test/session.ts`) before rendering: it stores a token and answers `GET /v1/auth/me`.
- **Pure logic** (`shared/lib`, `listing-values.ts`, …) gets plain unit tests. Use `vi.useFakeTimers()` / `vi.setSystemTime()` for anything that reads the clock.
- **Components and pages** render with `renderWithProviders(ui, { url, path })` (`src/test/render.tsx`): a fresh QueryClient without retries, a memory data router (check `router.state.location` for URL changes) and `MotionConfig`. Use the returned `user` (user-event) to click and type.
- **Data comes from `fakeApi`** (`src/test/fake-api.ts`). It replaces the transport of the axios instance in `http.ts`, so the generated hooks, TanStack Query, the auth header and `problemMessage()` all run for real. Describe the server with `fakeApi.on('GET', '/v1/listings/:id', (req) => ({ body }))`, return `problem(status, detail)` for ProblemDetails errors and `deferred()` to hold a response for loading states (`apiError(status, detail)` builds the same error for pure functions that take one), then assert requests with `fakeApi.calls(...)`. A request without a route fails and logs an error. **Never `vi.mock` the generated hooks or `http.ts`**: hand-written hook results break as soon as a component reads another field, and tests must survive refactors.
- **Query like a user:** `getByRole(…, { name })`, `getByLabelText`, `getByText`. No snapshots, no class names, no test ids for things a user can see, no assertions on internal state.
- `setup.ts` runs before every file: jest-dom matchers, cleanup and a cleared `localStorage` after each test, a fake API reset, stubs for `matchMedia`, `IntersectionObserver`, `ResizeObserver` and `scrollTo`, and `MotionGlobalConfig.skipAnimations` so content is on screen at once.

### End-to-end tests (Playwright)

`npm run test:e2e` runs `e2e/*.spec.ts` in Chromium against the real app. Locally only for now: CI doesn't run it. Install the browser once with `npx playwright install chromium`.

- **Its own servers.** `playwright.config.ts` starts the API (`dotnet run`, Development) and Vite on the ports in `e2e/ports.ts` (5081 / 5174), next to the usual ones, so your running `dotnet run` / `npm run dev` and their database are never touched. The API gets the same settings as CI's api-contract job: its own SQLite file (`campusmarket-e2e.db` in the system temp folder), a throwaway JWT key and a looser login rate limit. The first run builds the API, so it takes longer.
- **Each test makes its own data** through the API helpers in `e2e/api.ts` (`aMember`, `registerAndSignIn`, `publishListing`, unique names from `unique()`), then uses the browser only for the flow it's about. Never rely on the Development seed data or on another test: tests run in parallel and again on the same database.
- Query like a user here too (`getByRole`, `getByLabel`). A text that appears both in a toast and on the page is scoped to its region (`getByRole('main')`, `getByRole('region', { name: /Notifications/ })`).
- A failure leaves a screenshot and a trace in `test-results/` (`npx playwright show-trace …`) and an HTML report in `playwright-report/`; both are ignored by git.

## Keeping these rules current

- When the user corrects a pattern or a new frontend convention is agreed, update this file in the same change and say which rule changed. Don't keep project conventions only in personal memory: collaborators' sessions would never see them.
- Prefer enforcing a rule (an oxlint rule in `.oxlintrc.json`, a check in `scripts/`, part of `npm run check`) over describing it. When you add a check, document it here.
