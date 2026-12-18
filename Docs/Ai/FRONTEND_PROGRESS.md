# RagAssistant Frontend — Progress & Continuation

> **Purpose:** Primary document for understanding project progress and continuing development.
> Read this first in every new task. Append new task history; never delete previous entries.
> **Companion docs:** `FRONTEND_RULES.md` (rules), `FRONTEND_ARCHITECTURE.md` (as-built),
> `Docs/Guides/FRONTEND_USER_GUIDE.md`, `Docs/Changelog/FRONTEND_CHANGELOG.md`.

---

## Quick answers

1. **Where are we now?** A working Blazor Web App (Interactive Server) with authentication,
   registration, a documents management page, and a streaming RAG chat page. Landing, login, and
   registration pages are built. Development rules and documentation standards were established in
   Task 0.1. Task 0.2 added the shared theme layer (light/dark), the Persian/English localization
   infrastructure, browser-persisted preferences, and the shell/theme/language controls. Task 0.3
   added the public SEO baseline: server-rendered route metadata from a central catalog, robots.txt,
   a configurable-domain sitemap endpoint, and noindex directives for auth/private pages. Task 0.4
   added landing-page-only server prerendering so the Landing `h1`, description, CTA links and
   feature content are present in the initial HTML without prerendering routed/auth pages. Task 0.5
   localized all core pages into Persian/English via the shared `.resx` resources and completed the
   Landing LTR mirror stylesheet.
2. **What has been completed?** See "Completed baseline" and "Task 0.2"–"Task 0.5" below.
3. **What is still incomplete?** The `ReconnectModal` system dialog and old unused helper text
   classes remain untranslated; production SEO configuration (`Seo:PublicBaseUrl`, `robots.txt`
   sitemap line, `og:image`) is pending; future public routes would need explicit prerender
   decisions; legacy template pages/`Forms`/`DocumentForm` cleanup remains. See "Incomplete /
   pending".
4. **Where should development continue?** See "Recommended next task".

---

## Completed baseline (as of 2026-12-14)

### Authentication & accounts
- Circuit-scoped token store with single-flight refresh and protected session persistence.
- Login page (`/login`), registration page (`/register`), logout from the main layout.
- `AuthorizeRouteView`-based route protection; anonymous users redirected to login with return URL.
- JWT claim projection (identity, roles, permissions) for UI display/gating.

### Documents
- `/documents` page: list, search, pagination, upload, edit metadata, details, delete confirmation.
- `DocumentService` wraps the generated client; client-side validation mirrors backend rules.
- Permission-aware actions; localized status/type presentation.

### Chat
- `/chat` page with conversation sidebar, message view, sources, composer, typing indicator.
- Real SSE streaming via `ChatStreamingClient` (generated `ChatStreamAsync` is not usable).
- Safe Markdown rendering, sticky auto-scroll, stop/cancel.

### Landing & auth shell
- Persian RTL landing page (`/`) with marketing sections, own theme assets.
- Auth pages use a shared `EmptyLayout` and `wwwroot/css/auth.css`.

### Navigation
- `NavMenu` links: Home, Chat, Documents.

### Legacy/template pages still present
- `/counter`, `/weather` (template pages, `[Authorize]`) remain in the project.
- Solution-root `Forms/` and `DocumentForm/` are standalone HTML demos, not part of the Blazor app.

---

## Incomplete / pending

| Item | Status | Notes |
|---|---|---|
| Dark/light theme switching | **Implemented (Task 0.2)** | CSS tokens in `wwwroot/css/theme.css`, `ThemeService`, `PreferencesControls`; landing dark overrides in `landing-theme.css` |
| Localization infrastructure | **Implemented (Task 0.2)** | `.resx` under `Resources/`, `LocalizationService` + `IStringLocalizer`; `fa`/`en`; 431 keys with EN/FA parity |
| Translating all existing content | **Implemented for core pages (Task 0.5)** | Landing, Login, Register, Home, Documents, Chat, layouts, AuthBrand/RedirectToLogin/NotFound/Error localized via `Loc["key"]`; services + validation localized; see remaining untranslated items below |
| Landing LTR mirroring | **Implemented (Task 0.5)** | `wwwroot/landing/css/landing-ltr.css` mirrored layout under `[dir="ltr"]`; directional icons depend on `Loc.IsRightToLeft`; RTL visuals preserved; not browser-verified |
| Remaining untranslated UI | Minimal | `ReconnectModal` system dialog stays English (static SSR); unused legacy helper string constants in `AuthenticationMessages`/`DocumentMessages`/`ChatMessages`/`DocumentUiText`/`DocumentStatusInfo`; technical labels (PDF, Word, Excel, CSV, AI, brand) |
| `robots.txt` | **Implemented (Task 0.3)** | `wwwroot/robots.txt`; login/register remain crawlable for `noindex`; private/system routes disallowed |
| Sitemap | **Implemented, configurable (Task 0.3)** | `/sitemap.xml` returns XML only when `Seo:PublicBaseUrl` is configured; otherwise HTTP 503 with explanatory text. Only `/` included |
| Canonical / Open Graph | **Implemented (Task 0.3)** | Server-rendered in `App.razor` from `SeoCatalog`; canonical + `og:url` only when `Seo:PublicBaseUrl` set; no `og:image` (no suitable existing image) |
| Public page body in initial HTML | **Implemented for `/` only (Task 0.4)** | Landing is prerendered via a landing-only interactive island in `App.razor` (full content + head in initial HTML). Routed/auth pages remain `prerender: false` (auth token restore needs JS). See limitations |
| Landing page `h1` | **Implemented (Task 0.4)** | Hero heading changed from `h2` to `h1` (`.landing-hero-title`), styles mirrored for `h1`; single `h1` in Landing |
| Root `<html lang>` / `dir` | **Resolved (Task 0.2)** | Defaults `fa`/`rtl`; pre-paint script applies persisted preference; updated by `LocalizationService` |
| Stale test project reference | **Broken** | `RagAssistant.Web.slnx` references a deleted test project (see below) |
| Legacy template pages | Present | `/counter`, `/weather` are template leftovers |
| Live API verification | Blocked | API at `https://localhost:7189` not reachable in the dev environment |
| `Forms/`, `DocumentForm/` | Present | Standalone HTML demos; decide whether to keep or remove |
| Pre-existing `DocumentService.cs` edit | Warning | User working-tree change causes `CS8625` warning on build; not part of Task 0.2 |

---

## Known issues / unresolved items

1. **Stale solution reference (build blocker for solution-wide builds).**
   `RagAssistant.Web.slnx` still lists `RagAssistant.Web.Tests/RagAssistant.Web.Tests.csproj`, but
   that directory was intentionally deleted. A solution-wide build will fail to resolve it.
   **Do not recreate the test project** (see no-testing policy). Recommended user action: remove the
   stale `<Project>` entry from `RagAssistant.Web.slnx`, or build the Web project directly
   (`dotnet build RagAssistant.Web/RagAssistant.Web.csproj`). This is recorded, not auto-fixed,
   because Task 0.1 is documentation-only.
2. **Prerendering** → **Landing `/` is prerendered** (Task 0.4), so its content is in the initial
   HTML. Routed pages (`/login`, `/register`, `/home`, `/chat`, `/documents`, …) still use
   `prerender: false` because authentication state requires JS interop (`ProtectedSessionStorage`).
   Enabling prerendering for any other route requires an explicit safe design (avoid mounting
   `AuthorizeRouteView`/token restoration during prerender).
3. **No `/me` endpoint** → identity/permissions come only from JWT claims (display only).
4. **Sessions are per-tab** (`ProtectedSessionStorage`); a new tab requires a new sign-in.
5. **Multipart uploads** cannot be replayed after a 401 (streaming body); surfaces as session expired.
6. **No document download/preview, sorting, or indexing-status endpoints** in the API contract.

---

## Pending manual configuration / verification

- Point `Api:BaseUrl` (`appsettings.json`) at a reachable Backend and ensure the Backend JWT secret
  is configured before attempting live login.
- **Set `Seo:PublicBaseUrl`** in `appsettings.json` (or environment variable
  `Seo__PublicBaseUrl`) to the verified absolute production URL. Until then canonical URLs/`og:url`
  are omitted and `/sitemap.xml` returns 503. After configuring it, add the absolute `Sitemap:`
  line to `wwwroot/robots.txt` (currently commented placeholder).
- Decide the fate of the stale test-project reference in `RagAssistant.Web.slnx` (see above).
- Decide whether to keep or remove legacy template pages and the standalone `Forms/` /
  `DocumentForm/` folders.

---

## Recommended next task

**Task 0.6 — Production SEO Configuration & System UI Cleanup:** set/document `Seo:PublicBaseUrl`,
add the `robots.txt` `Sitemap:` line for the real domain, provide a suitable `og:image`, and localize
the static `ReconnectModal` system dialog if needed. Optionally remove the now-unused legacy
message-constant classes.

> Alternative: **Bilingual visual QA/manual browser review** of the Landing page in English LTR,
> light/dark themes and mobile layout (Task 0.5 could not perform browser-level verification).

---

## Task history

### Task 0.1 — Establish Frontend Development Rules & Documentation Standards
- **Date:** 2026-12-14
- **Type:** Documentation and configuration only (no application code changed).
- **Completed:**
  - Inspected the Frontend solution, existing docs, and conventions.
  - Created `Docs/Ai/FRONTEND_RULES.md` (architecture, UI/UX, Blazor, API/security, SEO, scope,
    strict no-testing policy, mandatory documentation).
  - Created `Docs/Ai/FRONTEND_ARCHITECTURE.md` (as-built architecture).
  - Created `Docs/Ai/FRONTEND_PROGRESS.md` (this file; baseline + continuation).
  - Created `Docs/Guides/FRONTEND_USER_GUIDE.md` (Persian operator guide).
  - Created `Docs/Changelog/FRONTEND_CHANGELOG.md` (changelog + first entry).
- **Pages/components/API integrations:** none modified.
- **Known limitations recorded:** stale test-project reference; no theme/localization/SEO assets;
  prerendering-disabled SEO constraint; legacy template pages.
- **Decisions:** documentation lives at workspace-root `Docs/`; active rules/progress under
  `Docs/Ai/`; existing `RagAssistant.Web/docs/*.md` preserved as historical references.
- **Testing:** No tests were written; no test project was created/recreated; no test files were
  added or modified. No build was executed for this documentation-only task (nothing to compile).

### Task 0.2 — Theme & Localization Foundation
- **Date:** 2026-12-18
- **Type:** Infrastructure, styling, and documentation (no Backend/database/generated-client changes).
- **Completed:**
  - **Theme infrastructure:** `wwwroot/css/theme.css` token layer (`--ra-*` light/dark),
    `wwwroot/css/landing-theme.css` dark overrides for the landing template. Refactored
    `app.css`, `MainLayout`, `NavMenu`, `auth.css`, `Documents.razor.css`, all Chat scoped CSS,
    `ReconnectModal`, `Login.razor.css`, and `landing-rtl.css` to consume the shared tokens.
    Added `data-bs-theme` synchronization for Bootstrap 5 components.
  - **Theme state/persistence:** scoped `Preferences/ThemeService.cs` + `AddRagAssistantTheme()`;
    `wwwroot/js/preferences.js` stores `ragassistant.theme` in `localStorage`; defaults to browser
    `prefers-color-scheme` only when no explicit choice exists (not persisted until toggled).
    Pre-paint inline script in `App.razor` avoids a wrong-theme flash.
  - **Localization infrastructure:** `Resources/SharedResources.resx` (neutral/en) and
    `Resources/SharedResources.fa.resx`, `IStringLocalizer<SharedResources>`, scoped
    `Localization/LocalizationService.cs` (culture-safe lookups, `Changed` event, missing-key
    fallback), `AddRagAssistantLocalization()`. Supported cultures: `fa` (default, RTL) and `en`
    (LTR). Persistence via `localStorage` key `ragassistant.lang` through `preferences.js`.
  - **Shared controls:** `Components/Layout/PreferencesControls.razor` (+ scoped CSS) with an
    accessible theme toggle (`aria-label`, `aria-pressed`, focus ring) and a language selector
    (labelled `<select>`). Placed in `MainLayout` header, landing navigation, and `EmptyLayout`
    (Login/Register). `EmptyLayout.razor.css` positions the auth-page controls.
  - **Layout/direction integration:** `App.razor` root defaults `lang="fa" dir="rtl"` and applies
    persisted preferences before paint; removed hard-coded `dir="rtl"`/`lang="fa"` from
    MainLayout/LandingLayout/Login/Register/Documents and removed CSS `direction: rtl` overrides
    (app shell, auth, documents). Converted auth input/icon/toggle/point offsets to logical
    properties for LTR. Chat's `Language` property now tracks `LocalizationService` (streaming code
    untouched) so its direction/labels follow the selected language.
  - **Localized labels (limited demo):** brand tagline, nav (Home/Chat/Documents), sign in/out,
    session-checking, error bar, Home page labels, and preference controls.
- **System theme:** `Chat` continues to use `ChatOperationText` for `fa`/`en` labels; Chat
  streaming implementation unchanged.
- **Known limitations:**
  - Most page body content is still hard-coded Persian (Landing, Login/Register, Documents, Chat
    body/labels); only the infrastructure and common shell labels are localized.
  - Landing layout mirroring for LTR is incomplete (template RTL customisations remain applied).
  - Language/theme selection applies after circuit startup for non-default localStorage values
    (root attributes themselves are corrected pre-paint by the inline script).
  - Pre-existing `DocumentService.cs` working-tree edit causes one `CS8625` build warning.
- **Build verification:** `dotnet build RagAssistant.Web.csproj --no-incremental` succeeded with
  1 pre-existing warning (DocumentService.cs CS8625) and 0 errors. Shell smoke check over HTTP
  confirmed `/`, `/css/theme.css`, `/css/landing-theme.css`, and `/js/preferences.js` return 200 and
  the shell contains the pre-paint script and theme links.
- **Testing:** No tests were written; no test project was created/recreated; no test files were
  added or modified. No tests were executed. Interactive behaviour (theme toggle, language switch,
  persistence across refresh) was verified by code inspection and build/shell smoke checks only,
  not in a live browser.

### Task 0.3 — Public SEO Baseline
- **Date:** 2026-12-18
- **Type:** SEO metadata, crawling assets, minimal endpoint, documentation (no Backend/database/
  generated-client/rendering-architecture changes).
- **Route classification finalised:**
  - Public, indexable: `/` only.
  - Public auth pages (`noindex, follow`): `/login`, `/register`.
  - Authenticated/private (`noindex, nofollow`): `/home`, `/chat`, `/documents`, `/counter`,
    `/weather`.
  - System (`noindex, nofollow`): `/not-found`, `/Error`; unknown paths fall back to `noindex,
    nofollow`.
- **Completed:**
  - `Seo/` service layer: `SeoOptions`, `SeoPageMetadata`, `SeoCatalog` (central path→metadata
    catalog, default Persian titles/descriptions, robots directives, indexable flag, OG flag),
    `SeoService` (configurable base URL validation, canonical/OG URL builder, sitemap XML builder),
    `SeoExtensions` (`AddRagAssistantSeo`).
  - **Server-rendered head metadata:** `App.razor` reads the request path via
    `IHttpContextAccessor` and renders `<title>`, meta description, robots, canonical (when
    configured) and Landing Open Graph tags into the initial HTML. Removed per-page
    `<PageTitle>`/metadata `<HeadContent>` to avoid duplicate tags; kept Landing/Login/Register
    stylesheet links in `<HeadContent>`.
  - **Client navigation sync:** `Components/Seo/SeoHeadUpdater.razor` (in `Routes.razor`; no markup)
    + `wwwroot/js/seo.js` update the existing head elements in place on
    `NavigationManager.LocationChanged`.
  - **Configuration:** `appsettings.json` gains `"Seo": { "PublicBaseUrl": "" }`. No production
    domain was invented; canonical/`og:url` are omitted and `/sitemap.xml` returns 503 until it is
    configured.
  - **robots.txt:** `wwwroot/robots.txt` allows `/`, disallows private/system routes, keeps
    `/login` and `/register` crawlable so `noindex` can be read, and contains a commented
    `Sitemap:` placeholder to fill once the domain is configured.
  - **Sitemap endpoint:** `GET /sitemap.xml` in `Program.cs` returns `application/xml` with
    absolute URLs for indexable pages (currently only `/`) when `Seo:PublicBaseUrl` is set; 503
    with explanatory plain text otherwise.
  - **No `og:image`:** no suitable existing social image exists (only `favicon.png` and template
    assets); documented instead of inventing one.
- **Actual HTTP verification (non-test smoke checks):**
  - Unconfigured base URL: `GET /` 200, single `<html>`, server HTML contains title, description,
    `og:type`, `og:site_name`, `og:title`, `og:description`, `og:locale`; no canonical/`og:url`.
    `/login` and `/register` return `robots: noindex, follow` plus unique title/description;
    `/home`, `/documents`, `/chat` return `noindex, nofollow`; `/robots.txt` 200 `text/plain`;
    `/sitemap.xml` 503 with configuration message; `/js/seo.js`, `/js/preferences.js`,
    `/css/theme.css` 200.
  - Temporary env override `Seo__PublicBaseUrl=https://example.test/`: `/` returned
    `rel=canonical https://example.test/` and `og:url https://example.test/`;
    `/sitemap.xml` returned 200 `application/xml` containing only
    `<loc>https://example.test/</loc>`.
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` succeeded, 0 errors, 1
  pre-existing warning (`Documents/DocumentService.cs(91,45): CS8625`).
- **SEO limitations:** page body content remains client-rendered because prerendering is disabled;
  Search engines that only read initial HTML will see metadata and robots directives but not the
  Landing content. Metadata is Persian to match current content; page content/localized metadata
  remain future work. Client-side navigation metadata update was verified by code inspection (no
  browser automation run).
- **Testing:** No tests were written; no test project was created/recreated; no test files were
  added or modified. No tests were executed.

### Task 0.4 — Public Landing Page Server Prerendering
- **Date:** 2026-12-18
- **Type:** Rendering/scoped prerender, semantic heading, documentation (no Backend/database/
  generated-client/test changes).
- **Architecture assessment:**
  - The app uses Interactive Server with `Routes` rendered at `prerender: false`. Enabling prerender
    on `Routes` for `/` was tested and produced the Landing HTML, but it also mounted
    `CascadingAuthenticationState`/`AuthorizeRouteView` during prerender, causing
    `ProtectedSessionStorage` JS interop to run at an invalid phase (logged
    `SessionTokenStore` warning) and conflicting with the documented auth design. That approach was
    rejected; global prerendering was not enabled.
  - Final safe approach: `App.razor` branches on the request path. For `/` (query string ignored)
    it renders `LandingLayout` statically around a single prerendered interactive server island
    (`InteractiveServerRenderMode(prerender: true)`) containing `<Landing>`, and uses the same
    prerender-true mode for `HeadOutlet` so Landing `<HeadContent>` stylesheet links appear in the
    initial HTML. For every other path it renders `<Routes @rendermode="InteractiveMode" />`
    (`prerender: false`) exactly as before.
  - Because the landing island is outside the interactive Router on initial `/`, the auth provider,
    token store and `AuthorizeRouteView` are never touched during prerender (no warnings, no auth
    behavior change).
- **Implementation details:**
  - `Components/App.razor`: added `LandingMode = new InteractiveServerRenderMode(prerender: true)`,
    request-path check, conditional landing branch with explicit `LandingLayout Body` render
    fragment, and `PageRenderMode` for `HeadOutlet` (prerender true only for `/`). Other routes keep
    `InteractiveMode` (`prerender: false`).
  - `Components/_Imports.razor`: added `@using RagAssistant.Web.Components.Pages` for `<Landing>`.
  - `Components/Pages/Landing.razor`: hero heading changed from `h2` to a single `h1`
    (`landing-hero-title`); login anchors (`<a href="login">`, 7 occurrences) received
    `data-enhance-nav="false"` so navigation from the standalone initial landing document performs
    a normal full-page load to `/login` where the routed app runs.
  - `wwwroot/landing/css/landing-rtl.css` and `wwwroot/css/landing-theme.css`: added matching `h1`
    selectors alongside the hero `h2` rules (including responsive and dark-theme selectors).
  - No changes to `Routes.razor`, authentication, Chat streaming, Documents, API client, theme or
    localization services.
- **Lifecycle / duplicate-init check (code inspection):**
  - Landing has no data loading; `landing.js` is imported only in `OnAfterRenderAsync`, which runs
    only after interactive hydration, not during prerender. Landing `DisposeAsync` handles a null
    module.
  - `PreferencesControls` subscribes in `OnInitialized` and calls JS initialization only in
    `OnAfterRenderAsync`; the prerender instance lives in the prerender scope and the interactive
    circuit initializes once. No duplicate event handling or JS init across prerender/hydration.
  - `SeoHeadUpdater` is not rendered on the initial landing branch (metadata is server-rendered and
    no client-side routing occurs there); on routed pages it works as before.
- **HTTP/HTML verification (non-test):**
  - `GET /` → 200, len ~36.9 KB; exactly one `<html lang="fa" dir="rtl" data-theme="light" data-bs-theme="light">`,
    one `<title>`, one meta description, one each `og:type`/`og:title`/`og:description`, zero
    `robots`/canonical/`og:url` (base URL unset), one `h1` (`اسناد خود را به پاسخ‌های دقیق و مستند
    تبدیل کنید`), one `landing-page` wrapper, Landing CSS links in initial head, and Landing content
    sections present (main banner, services with feature descriptions, about, clients, pricing,
    footer). No auth warning in server logs.
  - `GET /?utm_source=test` → 200 with the prerendered `h1` (path-based branch ignores query).
  - `/login`, `/register` → 200, single `<html>`, `robots: noindex, follow`, no Landing markup or
    Landing CSS, no prerendered page body (unchanged shell behavior).
  - `/home`, `/documents`, `/chat` → 200, single `<html>`, `robots: noindex, nofollow`, no Landing
    markup/CSS (unchanged).
  - Assets `/landing/css/landing-rtl.css`, `/landing/js/landing.js`, `/js/preferences.js`,
    `/js/seo.js`, `/css/theme.css`, `/robots.txt` all 200.
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` succeeded, 0 errors, 1
  pre-existing warning (`Documents/DocumentService.cs(91,45): CS8625`).
- **Remaining limitations:** Only `/` is prerendered; other routes remain client-rendered after
  circuit start (they are `noindex`/private). On initial `/` there is no interactive Router, so
  Login links do full-page navigation (verified by code inspection; not browser-tested). Interactive
  hydration/navigation and theme/language behavior were verified by code inspection and HTTP smoke
  checks only, not in a live browser.
- **Documentation updated:** `FRONTEND_RULES.md`, `FRONTEND_ARCHITECTURE.md`, `FRONTEND_PROGRESS.md`,
  `Docs/Guides/FRONTEND_USER_GUIDE.md`, `Docs/Changelog/FRONTEND_CHANGELOG.md`.
- **Testing:** No tests were written; no test project was created/recreated; no test files were
  added or modified. No tests were executed.

### Task 0.5 — Complete Core Pages Localization & Landing LTR Mirroring
- **Date:** 2026-12-18
- **Type:** Localization, landing LTR styling, small service/validation plumbing, documentation (no
  Backend/database/generated-client/test changes; Chat streaming and Documents operations preserved).
- **Localization coverage:**
  - **Landing:** all visible text (nav, hero, preview, services/features, about, testimonials,
    pricing/plans, newsletter/footer, accessibility labels) moved to `Landing.*` resources via
    `Loc`; Landing subscribes to `LocalizationService.Changed` and re-renders on language switch;
    arrow icons flip based on `Loc.IsRightToLeft`.
  - **Login / Register:** all labels, placeholders, headings, story panels, buttons, notes and
    accessibility labels localized (`Auth.*`). DataAnnotations `ErrorMessage` values use
    `Validation.*` keys and `Components/Localization/LocalizedValidationMessage.razor` translates
    them; both pages subscribe to `Loc.Changed`.
  - **Home / layouts:** existing shell/localized labels retained; `AuthBrand`, `RedirectToLogin`,
    `NotFound`, `Error` localized.
  - **Documents:** all markup, table headers, empty/loading/error states, statuses/descriptions,
    type labels, dialogs, pagination, notifications, tooltips/aria labels localized via `Doc.*`.
    `DocumentMetadataValidator` now takes `LocalizationService`; `DocumentFormat.DisplayName` takes
    `LocalizationService`; `EditDocumentModel` receives `Localizer`; page subscribes to `Loc.Changed`.
    Upload/edit/delete code paths unchanged apart from message/validation localization.
  - **Chat:** header/sidebar/empty state/composer/operation selector/document picker/message and
    source labels localized via `Chat.*`; `ChatOperationText` now uses `LocalizationService`;
    `ChatDocuments` DisplayName/StatusLabel accept `LocalizationService`; all chat components inject
    `Loc`. Streaming service/event handling and request contracts were **not** changed.
  - **Services:** `AuthenticationService`, `RegistrationService`, `DocumentService` and
    `ChatService` inject scoped `LocalizationService` and return localized fallback messages
    (API envelope messages still pass through). No API contracts/signatures changed.
- **Resources:** `Resources/SharedResources.resx` (English) and `Resources/SharedResources.fa.resx`
  (Persian) extended from 29 to 431 keys each; verified key parity and that all 417 static
  references (`Loc["..."]`, `_loc["..."]`, `loc["..."]`) resolve to existing keys.
- **Landing LTR:** added `wwwroot/landing/css/landing-ltr.css` (referenced from Landing
  `HeadContent` after `landing-rtl.css`) with `[dir="ltr"]` overrides for header logo/nav,
  menu trigger, hero margins/button icon margins, decorative service/about/pricing shapes, service
  card radius/hover, testimonial offsets/alignment, pricing price position, footer columns,
  Bootstrap offsets and mobile margins/nav. Converted several RTL rules to logical `start`
  alignment / `margin-inline` in `landing-rtl.css`; RTL design preserved. Added LTR chevron mirror
  for Login/Register SVGs in `auth.css`.
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` succeeded, 0 errors, 1
  pre-existing warning (`Documents/DocumentService.cs(94,45): CS8625`).
- **Smoke verification (non-test):** `GET /` returned 200 (~53.6 KB) with decoded Persian resource
  text in h1/features/testimonials/footer, single `<html lang="fa" dir="rtl" ...>`, one `<title>`,
  one `<h1>`, and `/landing/css/landing-ltr.css` referenced once; all other routes returned 200
  with metadata; `/landing/css/landing-ltr.css`, `landing-rtl.css`, `theme.css`,
  `preferences.js`, `seo.js` returned 200. English text/LTR switching and the interactive pages
  were verified by code inspection, resource-key audit and build only — **not in a live browser**.
- **Chat/Documents preservation:** Chat streaming code path untouched; Documents upload/filter/
  delete/reindex operations untouched; only display/message strings changed.
- **Remaining untranslated/limitations:** `ReconnectModal` system dialog (static SSR); unused legacy
  helper string constants; metadata remains Persian; LTR visual layout not browser-verified.
- **Documentation updated:** `FRONTEND_RULES.md`, `FRONTEND_ARCHITECTURE.md`, `FRONTEND_PROGRESS.md`,
  `Docs/Guides/FRONTEND_USER_GUIDE.md`, `Docs/Changelog/FRONTEND_CHANGELOG.md`.
- **Testing:** No tests were written; no test project was created/recreated; no test files were
  added or modified. No tests were executed.