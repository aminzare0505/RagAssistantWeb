# RagAssistant Frontend — Changelog

> Append-only. Add a new entry after every task; never delete previous entries.
> Format: Task ID, title, date, summary, files created/modified, API integrations,
> breaking changes, known issues.

---

## [Task 1.1] Authentication & Session Integration Verification
- **Date:** 2026-12-18

### Summary
Verified the existing Blazor authentication/session implementation against the generated client and
the Backend `AuthController`/auth DTOs/JWT claim definitions, and fixed four concrete reliability
defects without changing the authentication architecture. Backend/Swagger at
`https://localhost:7189` remained unreachable (`curl (7) Failed to connect`), so verification is
static only: no live login/refresh/logout/registration smoke test and no browser verification were
performed. No Backend, database/SQL, generated-client or test files were changed.

### Verified flows
- **Login:** generated `LoginAsync` (`POST api/auth/login`) with `LoginRequest { username, password }`;
  success validates envelope/access token, stores tokens, projects JWT user, updates auth state and
  navigates to sanitized local `returnUrl` (default `/home`). Invalid credentials map 401 (and
  legacy 204) to invalid-credentials; 400/403/429/5xx/network/timeout/cancel mapped; password
  cleared; double-submit guarded.
- **Registration:** generated `RegisterAsync` (`POST api/auth/register`) with
  `RegisterUserRequest { userName, email, password }`; 201 envelope/value checked; 400/409/429/5xx
  mapped. Registration issues no tokens; success navigates to `login?registered=1` (preserving
  escaped `returnUrl`) and requires sign-in.
- **Token storage:** server memory + encrypted `ProtectedSessionStorage`; no tokens in
  `localStorage`, cookies, URLs or logs; `TokenSet.ToString` masks tokens; access expiry uses 60 s
  skew; expired refresh tokens cleared on restore; state provider treats expired refresh as
  anonymous.
- **Refresh:** single-flight semaphore + double-check on a dedicated handler-free named HttpClient;
  rotation persisted; 401 triggers one forced refresh + one buffered-body replay; failed refresh
  clears memory + persisted storage and yields anonymous state.
- **Logout:** best-effort refresh-token revoke on the auth-exempt path, then always clears local
  tokens/persistence and raises state change; `MainLayout` navigates to `/login` (replace).
- **Claims:** Backend emits `UserId`, `preferred_username`, `useremail`, `security_stamp`, `role`,
  `permission`; `AccessTokenReader` maps identity/role/permission claims from string or array
  shapes (display only; API authoritative).

### Defects fixed
1. `AuthenticationHeaderHandler`: added `api/auth/register` to `AuthenticationPaths` so public
   registration never attaches a bearer token or triggers a proactive refresh.
2. `AuthenticationHeaderHandler` + `ITokenStore`/`SessionTokenStore`: 401 replay passes the
   rejected access token; if another request already rotated the pair, the newer non-expired token
   is reused instead of forcing unnecessary additional refreshes (improves concurrent 401 handling).
3. `RefreshTokenApi`: handles refresh HTTP timeout (`TaskCanceledException` when caller did not
   cancel) as `null` per `IRefreshTokenApi`, allowing the token store to clear session state safely
   instead of leaking an unhandled timeout through the pipeline.
4. `AuthenticationHeaderHandler.TryClone`: clears default content headers before copying original
   content headers, avoiding duplicate/conflicting `Content-Type` on replayed String/Json content.

### HTTP client and handler readiness for Task 1.2
- Normal and streaming `HttpClient`s share the same scoped `AuthenticationHeaderHandler` chain;
  bearer attachment, proactive refresh and 401 replay are identical for both; refresh channel has
  no auth handler.
- Replay cloning copies request headers, so a future selectively attached `X-Tenant-Id` survives
  retries. No tenant header was added globally in this task.
- `TokensChanged` is the hook for clearing tenant state on logout/session invalidation; it can be
  raised while the refresh gate is held, so future subscribers must not synchronously call
  refresh/clear.

### Files created
- None.

### Files modified
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Authentication/AuthenticationHeaderHandler.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Authentication/ITokenStore.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Authentication/SessionTokenStore.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Authentication/RefreshTokenApi.cs`
- `Docs/Ai/FRONTEND_PROGRESS.md`
- `Docs/Ai/FRONTEND_ARCHITECTURE.md`
- `Docs/Changelog/FRONTEND_CHANGELOG.md`

### API integrations
- No API contract changes; existing generated auth methods retained unchanged. No new features or
  endpoints added. No tenant context implemented.

### Breaking changes
- None to user-visible behavior or architecture. Internal `ITokenStore.RefreshAsync` gained an
  optional `rejectedAccessToken` parameter (source-compatible with existing callers);
  `RefreshTokenApi` now treats request timeout as a refresh failure (`null` → session cleared,
  matching existing network/API failure policy).

### Known issues / limitations
- Live Backend/Swagger unavailable; authentication runtime behavior remains statically verified
  only. Existing `RagAssistant.Web/docs/authentication-architecture-assessment.md` §3.5 notes
  (204 invalid login / 200 logout failure) are stale versus the current controller's 401 envelopes;
  the frontend maps both 204 and 401 correctly.
- Refresh failures (401/429/5xx/network/timeout) sign the user out by design; multipart/streamed
  requests cannot be replayed after 401; sessions are per-tab; no `/me` endpoint; account security
  UI (change-password/logout-all) is still pending.
- Build warning `CS8625` at `Documents/DocumentService.cs:94` is pre-existing (Task 1.5 scope).

### Verification
- `dotnet build RagAssistant.Web.csproj --no-incremental` from
  `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web`: **Build succeeded, 0 errors, 1 warning**
  (`DocumentService.cs(94,45): warning CS8625`, pre-existing upload defect).
- Swagger probe: `curl.exe -k https://localhost:7189/swagger/v1/swagger.json` → connection failed
  (`HTTP 000`); no live API smoke checks performed.
- No browser verification was performed.

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added, modified, deleted or executed.
- No tests were executed.

---

## [Task 1.0] Backend Integration Assessment & Frontend Implementation Roadmap
- **Date:** 2026-12-18

### Summary
Assessment-only task: mapped the current Frontend (Blazor UI, services, generated NSwag client)
against the latest Backend API contract (generated client + targeted Backend controllers,
middleware, DTOs and documentation) and produced an implementation roadmap. **No application code,
Backend code, database/SQL, generated client or test files were changed.** Live Swagger at
`https://localhost:7189/swagger/v1/swagger.json` was unreachable, so no runtime/live-Swagger
verification was performed.

### Key findings
- **Tenant context missing (blocker):** Backend requires `X-Tenant-Id` (workspace `PublicId`) on
  documents, chat, current-workspace, limits/usage and organization-member routes; the Frontend
  attaches only the bearer token, so existing Documents/Chat calls now return 400. JWT is
  tenant-free; workspace discovery/current APIs exist but are unused; no selection/switcher or
  no-workspace state exists; never assume a Personal workspace; no switch endpoint exists.
- **Documents:** list/details/delete wired but blocked by missing tenant header; no visibility UI.
  Upload is broken: generated `DocumentsPOSTAsync` throws on null `visibility`/`file`, returns
  `Task` (cannot read Backend's anonymous 200 success/failure envelope), and
  `DocumentService.UploadAsync` passes nulls/ignores `file`. Metadata update sends visibility `0`
  because generated `UpdateDocumentRequest.Visibility` is non-nullable while the Backend expects
  nullable/1–2. No reindex/download/filter endpoints (failed indexing retried by Backend worker).
- **Chat:** custom SSE streaming preserved and already sends `selectedDocumentIds` and numeric
  `operation`; blocked only by missing tenant header (and picker visibility dependency).
  Q&A = 1 and Summarization = 2 implemented; Analysis = 3 and KeyPoints = 4 return 501.
- **Plans/quota/usage:** `Limits2Async`/`UsageAsync` exist but no UI; dimensions 1–6/periods 1–6;
  no Persian/Jalali date utility; no usage history/billing; subscription status missing from
  tenant limits; org overrides/plan assignment are platform-admin-only.
- **Organization:** create-organization and member list/add/roles/remove APIs exist, no UI; add
  member needs internal `userId` (no lookup/invitation); role ids require global `roles.read`;
  no org settings/rename/archive/delete/paging/suspend; effective tenant permissions
  (`documents.manage`, `members.view`, `members.manage`) are not exposed by any endpoint and are
  never in JWT claims (role names are informational only).
- **Security review:** token custody/ProtectedSessionStorage/no localStorage tokens/no token logs
  verified; stale-header-on-tenant-independent risk, cache clearing on workspace switch, service
  gating, 403/404 mapping and Backend debug `api/test/*` avoidance documented.
- **Swagger/generated-client mismatches:** upload envelope/return type/required fields, update
  visibility nullability/default `0`, generated `ChatStreamAsync` discarding body (custom streaming
  retained), nullable chat id, unnamed numeric enums, unused new APIs.

### Roadmap
Tasks 1.1 authentication/session verification → 1.2 tenant context + `X-Tenant-Id` → 1.3 workspace
discovery/selection/switcher/no-workspace → 1.4 documents list/details/delete/visibility →
1.5 document upload/update + contract resolution → 1.6 chat integration verification (streaming
preserved) → 1.7 account/security → 1.8 organization management (supported scope only) → 1.9
plan/quota/usage + Jalali dates → 1.10 remaining workflows/refinements. Detailed objectives, reuse,
APIs, dependencies, files, risks and manual acceptance criteria are in `FRONTEND_PROGRESS.md`.

### Files created
- None.

### Files modified
- `Docs/Ai/FRONTEND_PROGRESS.md` — Task 1.0 assessment, capability mapping, tenant/security review,
  Swagger/client mismatches, roadmap, risks, updated pending/recommended-next-task, Task 1.0 history.
- `Docs/Ai/FRONTEND_ARCHITECTURE.md` — contract status §5.4–5.6, tenant integration design status,
  contract mismatches, planned-route/workspace-switcher notes, generated-operation usage update.
- `Docs/Changelog/FRONTEND_CHANGELOG.md` — this entry.

### API integrations
- None implemented or changed (assessment only).

### Breaking changes
- None to code/behavior (no code changed). Recorded existing runtime break: missing tenant context
  blocks documents/chat/workspace/limits/usage/members API calls; upload/update have contract
  mismatches.

### Known issues / limitations
- Live Backend/Swagger unreachable during assessment; all findings are static. Backend runtime
  prerequisites (unapplied migrations/scripts, plan seeding, missing visibility/chat-tenant
  migrations) remain operator-owned.
- Contract gaps to resolve with Backend: upload success/failure envelope, update visibility
  nullability, effective tenant-permission endpoint, subscription status/start in limits,
  membership user lookup/invitation/role catalog, organization settings, usage history, reindex.
- Existing limitations remain: no `/me` profile endpoint, multipart 401 replay unsupported,
  Chat Analysis/KeyPoints 501, legacy template pages and stale test-project reference.

### Verification
- Read-only code/contract/document inspection only; no source code was changed and no build was
  required/run. Swagger fetch at `https://localhost:7189/swagger/v1/swagger.json` failed
  (connection refused/unreachable). No live API calls or SQL/database operations were performed.

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added or modified.
- No tests were executed.

---

## [Task 0.5] Complete Core Pages Localization & Landing LTR Mirroring
- **Date:** 2026-12-18

### Summary
Completed Persian/English localization across all core pages using the existing `.resx` +
`LocalizationService` infrastructure, and added an LTR mirror stylesheet for the Landing page. No
Backend, database, generated-client, routing, rendering or test changes; Chat streaming and
Documents operations were preserved.

### Localization coverage
- Landing (nav, hero, preview, services, about, testimonials, pricing, footer, a11y).
- Login and Register (labels, placeholders, story panels, buttons, validation keys, a11y).
- Home, Documents (table, dialogs, statuses, validation, pagination, notices), Chat (header,
  sidebar, composer, operation selector, document picker, messages, sources, typing), shared
  layouts/nav/preferences, AuthBrand, RedirectToLogin, NotFound, Error.
- Services (Authentication, Registration, Document, Chat) return localized fallback messages;
  `DocumentMetadataValidator` and `DocumentFormat.DisplayName` / `ChatDocuments` accept
  `LocalizationService`; `ChatOperationText` now uses resource keys.

### Resource files
- `Resources/SharedResources.resx` and `Resources/SharedResources.fa.resx`: extended from 29 to 431
  keys each with EN/FA parity; all static key references verified to exist.

### Landing LTR
- Created `wwwroot/landing/css/landing-ltr.css` with `[dir="ltr"]` overrides (header, hero,
  sections, testimonials, pricing, footer, Bootstrap offsets, mobile) and referenced it in Landing
  `<HeadContent>`.
- Updated `wwwroot/landing/css/landing-rtl.css` to use logical `text-align: start`/`margin-inline`
  where safe while preserving Persian RTL visuals.
- Directional icons: Landing arrows switch via `Loc.IsRightToLeft`; Login/Register SVGs mirror
  under `[dir="ltr"]` in `auth.css`.

### Files created
- `Components/Localization/LocalizedValidationMessage.razor`
- `wwwroot/landing/css/landing-ltr.css`

### Files modified
- `Resources/SharedResources.resx`, `Resources/SharedResources.fa.resx`
- `Components/Pages/Landing.razor`, `Login.razor`, `Register.razor`, `Home.razor`,
  `Documents.razor`, `Chat/Chat.razor`, `Chat/ChatSidebar.razor`, `Chat/ChatMessage.razor`,
  `Chat/ChatSources.razor`, `Chat/ChatComposer.razor`, `Chat/ChatDocumentPicker.razor`,
  `Chat/ChatTypingIndicator.razor`, `NotFound.razor`, `Error.razor`
- `Components/Authentication/AuthBrand.razor`, `RedirectToLogin.razor`
- `Components/_Imports.razor`
- `Documents/DocumentService.cs`, `Documents/DocumentMetadataValidator.cs`,
  `Documents/DocumentFormat.cs`, `Authentication/AuthenticationService.cs`,
  `Authentication/RegistrationService.cs`, `Chat/ChatService.cs`, `Chat/ChatOperationText.cs`,
  `Chat/ChatDocuments.cs`
- `wwwroot/landing/css/landing-rtl.css`, `wwwroot/css/auth.css`
- Docs: `Docs/Ai/FRONTEND_RULES.md`, `FRONTEND_ARCHITECTURE.md`, `FRONTEND_PROGRESS.md`,
  `Docs/Guides/FRONTEND_USER_GUIDE.md`, `Docs/Changelog/FRONTEND_CHANGELOG.md`

### Verification
- `dotnet build RagAssistant.Web.csproj --no-incremental`: succeeded, 0 errors, 1 pre-existing
  warning (`Documents/DocumentService.cs(94,45): CS8625`).
- Resource audit: 431 keys in both resx files; key parity OK; all 417 static references exist.
- `GET /` → 200 (~53.6 KB) with decoded Persian resource text in h1/features/testimonials/footer,
  single `<html lang="fa" dir="rtl" ...>`, one `<title>`, one `<h1>`,
  `/landing/css/landing-ltr.css` referenced once; `/login`, `/register`, `/home`, `/documents`,
  `/chat`, `/not-found`, `/Error` → 200; theme/localization/SEO/landing assets → 200.
- English rendering and LTR mirroring were verified by code/resource inspection only, **not in a
  live browser**.

### Breaking changes
- None to public behavior/API. Service constructors gained a scoped `LocalizationService`
  dependency (resolved by DI); `ChatOperationText` methods now take `LocalizationService`.

### Known issues / limitations
- `ReconnectModal` system dialog remains English (static SSR).
- Dead legacy string classes (`AuthenticationMessages`, `DocumentMessages`, `ChatMessages` constants,
  `DocumentUiText` label methods, `DocumentStatusInfo` labels) are retained but no longer used by UI.
- Metadata remains Persian (`og:locale=fa_IR`).
- Pre-existing `DocumentService.cs` CS8625 warning remains.

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added or modified.
- No tests were executed.

---

## [Task 0.4] Public Landing Page Server Prerendering
- **Date:** 2026-12-18

### Summary
Made the public Landing page (`/`) render its main content in the initial server-generated HTML by
prerendering a **landing-only** interactive server island in `App.razor`. All other routes keep
`prerender: false` and the existing interactive routing/authentication behavior. The hero heading
now provides a single semantic `h1`. No backend, database, generated-client, test, Chat, Documents
or auth changes.

### Architecture decision
- Prerendering the existing `Routes` tree for `/` was tested first and rejected: it mounted
  `CascadingAuthenticationState`/`AuthorizeRouteView` during prerender and attempted
  `ProtectedSessionStorage` JS interop (invalid in prerender, logged a `SessionTokenStore` warning).
- Final approach: `App.razor` branches on the request path (`/`, query ignored). For `/` it renders
  `LandingLayout` statically with a `prerender: true` interactive `<Landing>` island and a
  `HeadOutlet` with `prerender: true` (so Landing `<HeadContent>` CSS links are in initial HTML).
  Other paths render `<Routes @rendermode="prerender: false">` unchanged. The auth provider/token
  store are never touched during prerender.

### Files created
- None.

### Files modified
- `Components/App.razor` — landing-only prerender branch, `LandingMode`, `PageRenderMode` for
  `HeadOutlet`
- `Components/_Imports.razor` — imported `RagAssistant.Web.Components.Pages`
- `Components/Pages/Landing.razor` — hero `h2` → `h1` (`landing-hero-title`); added
  `data-enhance-nav="false"` to the 7 login anchors
- `wwwroot/landing/css/landing-rtl.css`, `wwwroot/css/landing-theme.css` — `h1` selectors mirrored
  for hero heading (responsive + dark theme)
- Docs: `Docs/Ai/FRONTEND_RULES.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
  `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Guides/FRONTEND_USER_GUIDE.md`,
  `Docs/Changelog/FRONTEND_CHANGELOG.md`

### Components affected
`App`, `Landing`, `LandingLayout` (static wrapper via `Body` on initial `/`), `HeadOutlet`.
No changes to `Routes`, authentication, Chat, Documents, SEO catalog/head metadata, theme or
localization services.

### Verification
- `GET /` → 200 (~36.9 KB initial HTML): contains one `<html lang="fa" dir="rtl" ...>`, one
  `<title>`, one meta description, one each `og:type`/`og:title`/`og:description`, no
  robots/canonical/`og:url` (PublicBaseUrl unset), one `<h1>` hero heading, `landing-page` wrapper,
  Landing CSS links in head, and Landing sections (banner, services/features, about, clients,
  pricing, footer). No auth/prerender warnings in server logs.
- `GET /?utm_source=test` → 200 with prerendered `h1` (path check ignores query string).
- `/login`, `/register` → 200, single `<html>`, `robots: noindex, follow`, no Landing markup/CSS,
  unchanged shell output. `/home`, `/documents`, `/chat` → 200, `robots: noindex, nofollow`, no
  Landing markup/CSS.
- Assets `/landing/css/landing-rtl.css`, `/landing/js/landing.js`, `/js/preferences.js`,
  `/js/seo.js`, `/css/theme.css`, `/robots.txt` all 200.
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` succeeded, 0 errors, 1
  pre-existing warning (`Documents/DocumentService.cs(91,45): CS8625`).

### Breaking changes
- Landing hero heading tag changed from `<h2>` to `<h1>` (same visual styling via CSS aliases).

### Known issues / limitations
- Only `/` is prerendered; routed pages remain client-rendered after circuit start (they are
  `noindex`/private).
- On the initial prerendered `/` there is no interactive Router; login links perform full-page
  navigation (`data-enhance-nav="false"`). Interactive hydration/navigation and theme/language
  behavior were verified by code inspection and HTTP checks, not browser automation.
- Pre-existing `DocumentService.cs` CS8625 warning remains.

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added or modified.
- No tests were executed.

---

## [Task 0.3] Public SEO Baseline
- **Date:** 2026-12-18

### Summary
Added the public SEO foundation without changing the Blazor rendering/hosting architecture:
server-rendered route metadata from a central `SeoCatalog` (title, description, robots, canonical
when a public base URL is configured, Open Graph for Landing), client-side head sync during
navigation, `robots.txt`, and a configurable-domain `/sitemap.xml` endpoint. Auth and private pages
emit `noindex` directives and are excluded from the sitemap. No production domain was invented.

### Files created
- `Seo/SeoOptions.cs`, `Seo/SeoPageMetadata.cs`, `Seo/SeoCatalog.cs`, `Seo/SeoService.cs`,
  `Seo/SeoExtensions.cs`
- `Components/Seo/SeoHeadUpdater.razor`
- `wwwroot/js/seo.js`
- `wwwroot/robots.txt`

### Files modified
- `Components/App.razor` — server-rendered `<title>`/description/robots/canonical/OG from
  `SeoCatalog` via request path; added `seo.js`
- `Components/Routes.razor` — renders `SeoHeadUpdater`
- `Components/_Imports.razor` — added SEO namespaces
- `Components/Pages/Landing.razor`, `Login.razor`, `Register.razor`, `Documents.razor`,
  `Chat/Chat.razor`, `Home.razor`, `Counter.razor`, `Weather.razor`, `Error.razor` — removed
  per-page `<PageTitle>`/metadata `<HeadContent>` to avoid duplicate tags (kept stylesheet links)
- `Program.cs` — `AddHttpContextAccessor`, `AddRagAssistantSeo`, `/sitemap.xml` endpoint
- `appsettings.json` — added `"Seo": { "PublicBaseUrl": "" }`
- `Docs/Ai/FRONTEND_RULES.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
  `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Guides/FRONTEND_USER_GUIDE.md` — documentation updates

### Route classification
- Indexable: `/`
- `noindex, follow`: `/login`, `/register`
- `noindex, nofollow`: `/home`, `/chat`, `/documents`, `/counter`, `/weather`, `/not-found`, `/Error`,
  unknown paths

### Production domain configuration
- `Seo:PublicBaseUrl` is empty by default (no domain invented). Canonical/`og:url` are omitted and
  `/sitemap.xml` returns HTTP 503 until it is configured to a verified absolute http(s) URL.

### Verification
- Baseline server HTML for `/` contained only the shell (no title/description/robots/OG/`h1`).
- After changes (unconfigured base URL): `GET /` 200 with single `<html>`, server-rendered title,
  description and Open Graph (`og:type`, `og:site_name`, `og:title`, `og:description`, `og:locale`);
  no canonical; `/login` and `/register` return `noindex, follow`; `/documents`, `/chat`, `/home`
  return `noindex, nofollow`; `/robots.txt` 200; `/sitemap.xml` 503 with configuration message;
  `/js/seo.js`, `/js/preferences.js`, `/css/theme.css` 200.
- With temporary `Seo__PublicBaseUrl=https://example.test/`: `/` returned canonical and `og:url`
  `https://example.test/`; `/sitemap.xml` returned 200 `application/xml` with only
  `https://example.test/` in `<loc>`.
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` succeeded, 0 errors, 1
  pre-existing warning (`Documents/DocumentService.cs(91,45): CS8625`).

### Breaking changes
- Page-level `<PageTitle>`/metadata `<HeadContent>` were replaced by the central SEO catalog so that
  metadata is server-rendered and not duplicated. Titles/descriptions/robots values were preserved
  or expanded in `SeoCatalog`; authenticated and system routes now also emit `noindex, nofollow`.

### Known issues / limitations
- Page body content remains client-rendered (prerendering disabled); metadata is in the initial
  HTML, but initial HTML does not contain Landing content. Server-rendered public content requires
  a separate approved rendering change.
- No `og:image` emitted (no suitable existing social image).
- Metadata is Persian to match current page content.
- `robots.txt` `Sitemap:` line must be added manually after configuring `Seo:PublicBaseUrl`.
- Client-side navigation metadata sync verified by code inspection only (no browser automation).
- Pre-existing `DocumentService.cs` CS8625 warning remains.

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added or modified.
- No tests were executed.

---

## [Task 0.2] Theme & Localization Foundation
- **Date:** 2026-12-18

### Summary
Implemented shared light/dark theming via CSS custom properties and a circuit-scoped theme
service, plus Persian/English localization via .NET resource files and a circuit-scoped
localization service. Added accessible theme/language controls to the authenticated shell, landing
navigation, and auth layout. Preferences persist in browser `localStorage` (non-sensitive UI only)
and are applied pre-paint to avoid a theme flash. Existing page structure, Chat streaming, and API
code were preserved.

### Files created
- `wwwroot/css/theme.css` — shared `--ra-*` light/dark tokens and base root/body theming
- `wwwroot/css/landing-theme.css` — dark-theme overrides for the landing template
- `wwwroot/js/preferences.js` — safe localStorage read/write + document attribute application
- `Preferences/ThemeService.cs`, `Preferences/ThemeExtensions.cs`
- `Localization/LocalizationService.cs`, `Localization/LocalizationExtensions.cs`,
  `Localization/SharedResources.cs`
- `Resources/SharedResources.resx`, `Resources/SharedResources.fa.resx`
- `Components/Layout/PreferencesControls.razor` (+ `.razor.css`)
- `Components/Layout/EmptyLayout.razor.css`

### Files modified
- `Program.cs` — register theme/localization services
- `Components/App.razor` — root `lang`/`dir`/`data-theme`/`data-bs-theme` defaults, pre-paint
  script, theme stylesheet links, `preferences.js`
- `Components/_Imports.razor` — localization/preferences usings
- `Components/Routes.razor` — localized session-checking label
- `Components/Layout/MainLayout.razor` (+ `.css`) — controls, localized labels, removed hard-coded
  `dir`/`lang`, tokenized styles
- `Components/Layout/NavMenu.razor` (+ `.css`) — localized nav labels, tokenized styles
- `Components/Layout/EmptyLayout.razor` — preferences controls
- `Components/Layout/LandingLayout.razor` (+ `.css`) — removed hard-coded `dir`/`lang`, tokenized
  error bar
- `Components/Layout/ReconnectModal.razor.css` — tokenized colors
- `Components/Pages/Home.razor` — localized labels
- `Components/Pages/Landing.razor` — added preferences controls to navigation
- `Components/Pages/Login.razor`, `Components/Pages/Register.razor` — removed hard-coded `dir`
- `Components/Pages/Login.razor.css` — tokenized
- `Components/Pages/Documents.razor` — removed hard-coded `dir`/`lang`
- `Components/Pages/Documents.razor.css` — tokenized, removed `direction: rtl` overrides
- `Components/Pages/Chat/Chat.razor` — `Language` tracks `LocalizationService`; streaming unchanged
- `Components/Pages/Chat/*.razor.css` — tokenized colors/fallbacks
- `wwwroot/app.css` — tokenized base styles, auth shell helpers
- `wwwroot/css/auth.css` — tokenized, removed `direction: rtl`, logical offsets for LTR
- `wwwroot/landing/css/landing-rtl.css` — tokenized key colors, removed hard-coded `direction`

### Components affected
MainLayout, NavMenu, EmptyLayout, LandingLayout, PreferencesControls, Routes, Home, Landing, Login,
Register, Documents, Chat (language wiring only; streaming preserved).

### API integrations
- None added or changed.

### Build verification
- `dotnet build RagAssistant.Web.csproj --no-incremental`: **Succeeded**, 0 errors, 1 warning —
  `Documents/DocumentService.cs(91,45): warning CS8625` (pre-existing user working-tree change,
  unrelated to this task).
- Shell smoke check: `GET /` returned 200 with default `lang="fa" dir="rtl"` and the pre-paint
  script; `/css/theme.css`, `/css/landing-theme.css`, `/js/preferences.js` returned 200.
- Interactive theme/language behavior was verified by code inspection and build/smoke checks only,
  not in a browser.

### Breaking changes
- None.

### Known issues
- Most page content remains untranslated; only common shell labels were localized.
- Landing LTR mirroring is incomplete.
- Non-default persisted preferences are applied to component labels after circuit initialization
  (root attributes are corrected pre-paint).
- Pre-existing `DocumentService.cs` CS8625 warning (not introduced by this task).

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added or modified.
- No tests were executed.

---

## [Task 0.1] Establish Frontend Development Rules & Documentation Standards
- **Date:** 2026-12-14
- **Type:** Documentation and configuration only.

### Summary
Established the Frontend development rules, as-built architecture documentation, progress/continuation
tracking, a Persian operator guide, and this changelog. No application code, Backend code, database
objects, or test files were changed.

### Files created
- `Docs/Ai/FRONTEND_RULES.md`
- `Docs/Ai/FRONTEND_ARCHITECTURE.md`
- `Docs/Ai/FRONTEND_PROGRESS.md`
- `Docs/Guides/FRONTEND_USER_GUIDE.md`
- `Docs/Changelog/FRONTEND_CHANGELOG.md`

### Files modified
- None (application code untouched).

### API integrations
- None added or changed.

### Breaking changes
- None.

### Known issues
- `RagAssistant.Web.slnx` still references the deleted `RagAssistant.Web.Tests` project; solution-wide
  builds will fail until the stale entry is removed. Recorded, not auto-fixed (documentation-only task).
- No dark/light theme switcher, no localization infrastructure, and no SEO crawling assets
  (`robots.txt`, sitemap, canonical/OG) exist yet.
- Prerendering is disabled, limiting server-rendered SEO content.

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added or modified.
- No build was executed (documentation-only task; nothing to compile).
