# RagAssistant Frontend — Architecture

> **Status:** As-built baseline captured 2026-12-14 (Task 0.1); updated 2026-12-18 (Task 0.2:
> theme and localization infrastructure; Task 0.3: public SEO baseline; Task 0.4: landing-page
> server prerendering; Task 0.5: complete core-page localization and landing LTR mirroring;
> Task 1.0: backend API contract/integration assessment and roadmap — documentation only, no code
> changes; Task 1.1: authentication/session verification and targeted reliability fixes — see §6).
> **Scope:** Frontend solution only (`RagAssistant.Web`, `RagAssistant.Client`).
> **Rule:** This document describes the **actual** implementation. Update it whenever the
> architecture changes. For rules and standards see `FRONTEND_RULES.md`; for progress and next
> steps see `FRONTEND_PROGRESS.md`.

---

## 1. Solution and project structure

```
RagAssistant.Web.slnx                       (solution — currently references 3 projects, see §1.1)
└─ RagAssistant.Web/
   ├─ RagAssistant.Web/                     Microsoft.NET.Sdk.Web, net10.0 (Blazor Web App)
   │  ├─ Program.cs                         host, DI, middleware pipeline
   │  ├─ appsettings.json                   Logging + Api:BaseUrl / Api:TimeoutSeconds
   │  ├─ appsettings.Development.json       Logging only
   │  ├─ Properties/launchSettings.json     http :5004, https :7265 / :5004
   │  ├─ Authentication/                    token custody, auth service, state provider, handler
   │  ├─ Chat/                              chat services, models, markdown renderer, strings
   │  ├─ Documents/                         document service, validation, formatting, strings
   │  ├─ Localization/                      LocalizationService, DI extension, SharedResources marker
   │  ├─ Preferences/                       ThemeService, DI extension
   │  ├─ Seo/                               SeoOptions, SeoService, SeoCatalog, SeoPageMetadata, DI extension
   │  ├─ Resources/                         SharedResources.resx (neutral/en), SharedResources.fa.resx
   │  ├─ Components/
   │  │  ├─ App.razor                       HTML document host, server-rendered SEO head, pre-paint theme/lang script, landing-only prerender branch
   │  │  ├─ Routes.razor                    Router + AuthorizeRouteView + SeoHeadUpdater
   │  │  ├─ _Imports.razor
   │  │  ├─ Authentication/                 AuthBrand, RedirectToLogin
   │  │  ├─ Layout/                         MainLayout, EmptyLayout, LandingLayout, NavMenu, PreferencesControls, ReconnectModal
   │  │  ├─ Localization/                   LocalizedValidationMessage (DataAnnotations key translation)
   │  │  ├─ Seo/                            SeoHeadUpdater (client-side head sync; renders no markup)
   │  │  └─ Pages/                          Landing, Home, Login, Register, Documents, Chat/*, Counter, Weather, Error, NotFound
   │  ├─ docs/                              architecture assessment documents (see §10)
   │  └─ wwwroot/
   │     ├─ app.css                         global base styles (uses theme tokens)
   │     ├─ robots.txt                      crawler rules (crawlable login/register for noindex; private routes disallowed)
   │     ├─ css/theme.css                   shared light/dark design tokens
   │     ├─ css/landing-theme.css           landing dark-theme overrides
   │     ├─ css/auth.css                    auth page styles (token-based)
   │     ├─ js/chat.js                      chat scroll/composer/clipboard interop
   │     ├─ js/preferences.js               theme/language localStorage + document attributes
   │     ├─ js/seo.js                       updates head metadata on client-side navigation
   │     ├─ landing/                        landing template assets, landing-rtl.css, landing-ltr.css
   │     └─ lib/bootstrap                   Bootstrap 5 (CSS only)
   └─ RagAssistant.Client/                  Microsoft.NET.Sdk, net10.0 (class library, no UI)
      ├─ Generated/RagAssistantApiClient.cs NSwag output — GENERATED, DO NOT EDIT
      ├─ Configuration/                    ApiClientOptions, ApiClientNames
      ├─ Streaming/                        ChatStreamingClient (SSE), SseEventReader
      ├─ DependencyInjection.cs            AddRagAssistantApiClient(...)
      ├─ nswag.json                        NSwag contract definition
      └─ RagAssistant.Client.csproj

Legacy/template folders at solution root (NOT part of the Blazor app, kept for reference):
   DocumentForm/   standalone HTML/JS "cloud storage" demo (IndexedDB)
   Forms/          standalone HTML sign-up/login/chat templates (Colorlib)
```

### 1.1 Known solution state

- `RagAssistant.Web.slnx` still lists `RagAssistant.Web.Tests/RagAssistant.Web.Tests.csproj`, but
  that directory **no longer exists** (the test project was intentionally deleted). A solution-wide
  build will fail to resolve this reference until the stale entry is removed by the user. This is
  documented as a known baseline issue; it is **not** to be "fixed" by recreating tests. See
  `FRONTEND_PROGRESS.md`.

### 1.2 Target frameworks and packages

| Project | TFM | Notable packages |
|---|---|---|
| `RagAssistant.Web` | `net10.0` (Web SDK) | none beyond the shared framework; project reference to `RagAssistant.Client` |
| `RagAssistant.Client` | `net10.0` | `Microsoft.Extensions.Http` 11.0.0, `Microsoft.Extensions.Options.ConfigurationExtensions` 11.0.0, `NSwag.MSBuild` 14.8.0 (private) |

`Nullable` and `ImplicitUsings` are enabled in both projects. `BlazorDisableThrowNavigationException`
is enabled in the Web project.

---

## 2. Hosting and rendering model

- **Blazor Web App, Interactive Server only.** `AddRazorComponents().AddInteractiveServerComponents()`
  and `MapRazorComponents<App>().AddInteractiveServerRenderMode()`.
- **Routed pages keep prerendering disabled.** `Routes` is rendered with
  `new InteractiveServerRenderMode(prerender: false)`. Rationale: authentication state is restored
  from `ProtectedSessionStorage` (JS interop) inside the circuit; prerendering routed pages would
  mount `CascadingAuthenticationState`/`AuthorizeRouteView`, attempt token restoration during static
  rendering and render protected pages as anonymous. All `/login`, `/register`, `/home`, `/chat`,
  `/documents`, `/counter`, `/weather`, `/not-found`, `/Error` behavior is unchanged.
- **Landing-page-only prerendering (Task 0.4).** `App.razor` inspects the request path and, only for
  `/` (query string ignored), renders `LandingLayout` statically with a prerendered interactive
  server island (`new InteractiveServerRenderMode(prerender: true)`) containing `<Landing>`, instead
  of `<Routes>`. This keeps the Router/`AuthorizeRouteView`/token store out of the prerender entirely
  and puts the full Landing markup and Landing `<HeadContent>` stylesheets in the initial HTML.
  `HeadOutlet` uses the same prerender-true mode only for `/` (and `prerender: false` otherwise), so
  the Landing stylesheet links flow into the initial document.
  - **Why not prerender `Routes` for `/`:** that mounts `CascadingAuthenticationState` and triggers
    `ProtectedSessionStorage` JS interop during prerender (invalid at that phase; logs warnings and
    violates the auth design), so it was rejected in favour of the landing-only island.
  - **Navigation implications:** on the initial prerendered `/` document there is no interactive
    `Router`; the Landing login anchors carry `data-enhance-nav="false"`, so clicking them performs a
    normal full-page navigation to `/login`, where the normal interactive `Routes` app loads. When
    `/` is reached later through client-side navigation from another routed page, the Router renders
    Landing interactively as before (not prerendered). Hash links/animations are handled by
    `landing.js` after hydration.
  - **Lifecycle:** Landing performs no data loading or JS in initialization; `landing.js` is imported
    only in `OnAfterRenderAsync` (interactive only), so prerender does not touch JavaScript.
    `PreferencesControls` subscribes in `OnInitialized` and initializes JS only in
    `OnAfterRenderAsync`; the prerender scope is discarded and the interactive circuit initializes
    once. No duplicate initialization or duplicate data loading occurs.
- **Consequence for non-landing routes:** the HTTP response is the shell plus server-rendered SEO
  metadata; page body content renders when the circuit starts. The Landing response now includes its
  main content (h1, description, navigation/CTA links, feature sections) server-side. All API calls
  execute on the Web server inside the circuit; the browser never receives the API base URL or a
  token.
- **Endpoint authorization:** component endpoints are `AllowAnonymous()` at the HTTP level.
  Authorization is enforced **inside the circuit** by `AuthorizeRouteView` (see §6).
- No WebAssembly project exists. No `AddInteractiveWebAssemblyComponents()`.

Middleware pipeline (`Program.cs`):

1. `AddRazorComponents().AddInteractiveServerComponents()`
2. `AddRagAssistantApiClient(builder.Configuration)` — binds/validates `Api:*`, registers refresh channel
3. `AddRagAssistantAuthentication()` — token custody, auth service, handler, state provider
4. `AddScoped<IDocumentService, DocumentService>()`
5. `AddScoped<IChatService, ChatService>()`
6. `AddRagAssistantTheme()` — circuit-scoped `ThemeService`
7. `AddRagAssistantLocalization()` — `AddLocalization(ResourcesPath = "Resources")` + scoped `LocalizationService`
8. `AddHttpContextAccessor()` + `AddRagAssistantSeo(builder.Configuration)` — binds `Seo:*` and registers singleton `SeoService`
9. `UseExceptionHandler("/Error")` + `UseHsts()` (non-Development only)
10. `UseStatusCodePagesWithReExecute("/not-found")`
11. `UseHttpsRedirection()`, `UseAntiforgery()`, `MapStaticAssets()`
12. `MapRazorComponents<App>().AddInteractiveServerRenderMode().AllowAnonymous()`
13. `MapGet("/sitemap.xml", ...)` — XML sitemap when `Seo:PublicBaseUrl` is configured; HTTP 503 with an explanatory plain-text body otherwise

---

## 3. Pages and routes

| Route | Component | Layout | Access | Notes |
|---|---|---|---|---|
| `/` | `Pages/Landing.razor` | `LandingLayout` | Public | Marketing/landing page; Persian RTL; indexable; **prerendered on initial request** (landing-only island) with server HTML content/head; loads landing CSS/JS |
| `/login` | `Pages/Login.razor` | `EmptyLayout` | Public | Sign-in; `noindex, follow`; `returnUrl` support |
| `/register` | `Pages/Register.razor` | `EmptyLayout` | Public | Registration; `noindex, follow`; redirects to login with `registered=1` |
| `/home` | `Pages/Home.razor` | `MainLayout` | `[Authorize]` | Signed-in landing; shows roles/permissions |
| `/documents` | `Pages/Documents.razor` | `MainLayout` | `[Authorize]` | Document management (list/upload/edit/delete/dialogs) |
| `/chat` | `Pages/Chat/Chat.razor` | `MainLayout` | `[Authorize]` | RAG chat with SSE streaming |
| `/counter` | `Pages/Counter.razor` | `MainLayout` | `[Authorize]` | Template page (legacy) |
| `/weather` | `Pages/Weather.razor` | `MainLayout` | `[Authorize]` | Template page (legacy) |
| `/not-found` | `Pages/NotFound.razor` | `MainLayout` | Public | Status-code re-execute target |
| `/Error` | `Pages/Error.razor` | default | Public | Exception handler target |

Unknown routes render `Pages/NotFound` (set as `NotFoundPage` on the `Router`).

> **Not yet implemented (Task 1.0 roadmap):** no workspace selection/switcher route or component,
> no account/security page, no organization-management page and no plan/quota/usage page exist in
> the current build. Planned routes and their API dependencies are documented in
> `FRONTEND_PROGRESS.md` ("Backend integration assessment (Task 1.0)"). Any new private route must
> also be added to `SeoCatalog`, `robots.txt` and localization resources per `FRONTEND_RULES.md`.

---

## 4. Layouts and shared components

- **`MainLayout`** — authenticated shell: header with brand, `NavMenu`, `PreferencesControls`,
  user chip + sign-out (via `AuthorizeView`), `<main>` content, `#blazor-error-ui`. Does not set
  `dir`/`lang` itself; direction and language come from the document root.
- **`EmptyLayout`** — anonymous shell used by Login/Register; renders `PreferencesControls` in a
  fixed top corner (`EmptyLayout.razor.css`).
- **`LandingLayout`** — wraps the landing page; own `#blazor-error-ui`; inherits document direction.
  On the initial `/` request `App.razor` renders it statically around the prerendered interactive
  `<Landing>` island via its `Body` parameter; when Landing is opened through the Router it is
  applied by the Router as usual.
- **`PreferencesControls`** (`Components/Layout/PreferencesControls.razor` + scoped CSS) — shared
  accessible theme toggle and language selector; injected into MainLayout, Landing navigation, and
  EmptyLayout. Subscribes to `ThemeService.Changed` and `LocalizationService.Changed`.
- **`NavMenu`** — primary navigation: Home, Chat, Documents (inline SVG icons, localized labels).
  There is **no workspace switcher, account/security link, organization-management link or
  plan/usage link** yet (Task 1.0 roadmap). `MainLayout` has no workspace context display/selector.
- **`ReconnectModal`** — Blazor reconnection UI (+ scoped CSS/JS).
- **`AuthBrand`** — shared brand block used by auth pages.
- **`RedirectToLogin`** — renders for `NotAuthorized` and redirects to `/login?returnUrl=…`.
- **Chat components** (`Components/Pages/Chat/`): `Chat`, `ChatSidebar`, `ChatMessage`,
  `ChatSources`, `ChatComposer`, `ChatTypingIndicator` (+ scoped CSS each).
- **`FocusOnNavigate`** in `Routes.razor` focuses `h1` after navigation (accessibility).

---

## 5. Services and API integration

### 5.1 Generated client

- `RagAssistant.Client.Generated.IClient` / `Client` — NSwag-generated typed client, `net10.0`,
  `System.Text.Json`, `useBaseUrl:false` (base address supplied by `HttpClient`).
- Generation: `nswag.json` → `dotnet msbuild RagAssistant.Client.csproj -t:GenerateApiClient`.
  **Never edit the generated file.**
- Operations used by the app include auth (login/refresh/register/logout), documents
  (list/details/upload/update/delete), and chat (list/details/stream). Chat streaming uses a custom
  SSE client because the generated `ChatStreamAsync` discards the response body.
- **Generated operations not used by the app (Task 1.0):** workspace discovery/current
  (`WorkspacesAsync`, `CurrentAsync`), limits/usage (`Limits2Async`, `UsageAsync`), organization
  (`TenantsAsync`, `MembersGETAsync`, `MembersPOSTAsync`, `RolesPUT2Async`, `MembersDELETEAsync`),
  account security (`LogoutAllAsync`, `ChangePasswordAsync`), platform plans/limits/subscriptions/
  overrides, roles/permissions/users administration, and the backend debug `api/test/*` methods.
  The generated client is the API contract reference; never manually edit it. See §5.4–§5.6 for
  the Task 1.0 contract assessment.

### 5.2 Circuit-scoped HTTP

- `CircuitHttpClient` owns a per-circuit `HttpClient` (pooled `SocketsHttpHandler`) and exposes:
  - the normal API client (timeout = `Api:TimeoutSeconds`), and
  - a second streaming client sharing the same handler with infinite timeout (for SSE).
- `IClient` is resolved per circuit from `CircuitHttpClient`, so the bearer handler sees the
  circuit-scoped token store. This avoids `IHttpClientFactory` handler pooling leaking one user's
  credentials into another circuit.

### 5.3 Web-side services

| Service | Lifetime | Responsibility |
|---|---|---|
| `IDocumentService` → `DocumentService` | scoped | Wraps `IClient` document operations; maps envelopes/exceptions to `DocumentResult` |
| `IChatService` → `ChatService` | scoped | Paged reads via `IClient`; answers via `IChatStreamingClient` |
| `IAuthenticationService` → `AuthenticationService` | scoped | Login/logout/refresh/current user; error mapping |
| `IRegistrationService` → `RegistrationService` | scoped | Registration use case |
| `IChatStreamingClient` → `ChatStreamingClient` | scoped | SSE streaming over the streaming `HttpClient` |

No component performs HTTP directly; components call services.

### 5.4 Backend API contract status (Task 1.0 assessment)

- **Contract sources:** generated NSwag client + targeted Backend controllers/middleware/DTOs/docs.
  Live Swagger at `https://localhost:7189/swagger/v1/swagger.json` was **unreachable** during the
  Task 1.0 assessment, so no live Swagger-to-client diff was possible. See `FRONTEND_PROGRESS.md`
  §"Backend integration assessment (Task 1.0)" for the full capability mapping and roadmap.
- **Tenant-aware API shift:** all document routes (`api/documents*`), all chat routes
  (`api/Chat/*`), current workspace (`api/account/workspaces/current`), limits/usage
  (`api/account/workspaces/current/limits`, `.../usage`) and organization member routes
  (`api/tenants/current/members*`) are `[RequireTenantContext]`. They require the
  **`X-Tenant-Id`** header carrying the workspace `PublicId` (GUID). Missing/malformed selection →
  `400`; unusable/foreign workspace → `404`.
- **Tenant-independent API surface:** `api/auth/*`, `api/account/workspaces` (discovery),
  `POST api/tenants` (create organization), `api/platform/*`, `api/roles`, `api/permissions`,
  `api/users` and debug `api/test/*`. A present header is still resolved on these routes, so do not
  send a stale selection to them.
- **Workspace/identity model:** `GET api/account/workspaces` returns active memberships/tenants
  (`TenantPublicId`, `Name`, `TenantType`, `TenantStatus`, `MembershipStatus`, `IsOwner`,
  `IsPersonal`, `Roles`) and may be empty; `GET api/account/workspaces/current` requires the header.
  JWT tokens are **tenant-free**; selection is client state propagated via the header, with no
  switching endpoint. The frontend must not assume an implicit Personal workspace and must not
  derive tenant context from JWT claims or local storage.
- **Tenant-scoped permissions:** `documents.manage`, `members.view`, `members.manage` are granted
  only through tenant membership roles and are deliberately never emitted as JWT `permission`
  claims. No endpoint exposes effective tenant permissions (Backend R8); workspace `Roles` are
  informational, not authorization. UI gating cannot use actual tenant permissions yet.
- **Plans/quota/usage:** `Limits2Async` returns `EffectiveLimitsModel` (plan code/name, source,
  serviceable, validity/period, `Limits[]` for dimensions `1..6`); `UsageAsync` returns
  `TenantUsageModel` with per-rule dimensions/periods. Backend calculates Persian/Jalali periods in
  `Asia/Tehran`; no shared frontend Jalali date utility exists yet. Subscription status/start is not
  present in the tenant-limits response; usage history/billing have no endpoints; plan assignment
  and tenant overrides are platform-admin (`plans.manage`) only.
- **Organization management:** `POST api/tenants` creates an Organization; member list/add/replace
  roles/remove endpoints exist under `api/tenants/current/members*`. Adding a member requires an
  internal `userId` (no user lookup/invitation); role ids are obtained from global `api/roles`
  (`roles.read`), with no tenant-scoped role catalog; organization settings/rename/archive/delete
  and member paging/suspend are not implemented. Invitations are explicitly out of scope on the
  Backend.

### 5.5 Tenant integration design status (not yet implemented in Frontend)

The current frontend has **no tenant context implementation**: `AuthenticationHeaderHandler`
attaches only the bearer token, and both the normal and streaming `HttpClient`s share that handler
chain (`AuthenticationExtensions`). The planned design (Task 1.2–1.3 in the roadmap) is:

1. A circuit-scoped workspace context/service holding the validated selection and the workspace
   list; load `api/account/workspaces` after login/session restore on the server side of the
   circuit. Empty list → no-workspace state; no tenant-scoped calls are sent.
2. Header propagation for **tenant-scoped paths only**, added in the shared handler chain so normal
   and SSE streaming requests both carry `X-Tenant-Id`; disabled for auth/workspace-discovery/
   platform/debug paths. The 401 refresh replay must retain headers (the existing clone copies
   request headers, so the tenant header must be attached before send).
3. A workspace selector/switcher in the authenticated shell; switching updates the selection,
   invalidates workspace-scoped caches (documents, conversations, details, source-name map,
   limits/usage, members) and reloads data without re-authentication. The selection is cleared on
   logout/failed session renewal and kept circuit/tab-scoped (not shared `localStorage`).
4. Service-level gating: tenant-scoped service calls fail fast with a workspace-required result if
   no selection exists. Service error mappings must handle `400` (missing/invalid selection),
   `404` (unusable/foreign workspace → re-discover) and `403` (permission).
5. Streaming preservation: do not modify SSE parsing or cancellation; tenancy is carried only by
   the shared HTTP handler/request headers.

### 5.6 Known contract mismatches (Task 1.0)

- **`DocumentsPOSTAsync` (High):** generated method has nullable-default parameters but throws
  `ArgumentNullException` for null `visibility`/`file`; it returns `Task` (no response body) while
  the Backend returns an anonymous `200 { IsSuccess, Message, Id }` (also `200` on failure, Backend
  R7) and its generated 400/401 types expect `DocumentDtoApiResponse`. Current
  `DocumentService.UploadAsync` passes null `visibility` and null `file` (ignoring the created
  `FileParameter`) and uses the wrong cancellation token, so it fails before HTTP; even corrected,
  it cannot detect application failure from a 200. Backend contract decision + NSwag regeneration is
  required; never edit the generated file or invent a signature.
- **`UpdateDocumentRequest.Visibility` (High):** Backend model is `DocumentVisibility?` (null keeps
  persisted value; `0` invalid); generated DTO is non-nullable `DocumentVisibility` defaulting to
  `0`. `DocumentService.UpdateMetadataAsync` does not accept/set visibility, so update sends `0`
  and is rejected (400). Frontend has no visibility UI; `DocumentDto.Visibility` (`1=Private`,
  `2=Organization`) is not displayed.
- **Generated upload form fields:** `collectionName` is generated as required although the Backend
  treats it optional (current code sends empty string, accepted); visibility/file should be
  optional to match `CreateDocumentRequest`.
- **Chat streaming:** generated `ChatStreamAsync` discards the SSE body (existing reason for
  `ChatStreamingClient`, which must be preserved). It already supports `selectedDocumentIds` and
  numeric `operation`. Q&A `1` and Summarization `2` are implemented; DocumentAnalysis `3` and
  KeyPointsExtraction `4` are routed but return `501` (mapped to localized unavailable message).
- **`GetChatDetailsAsync`:** generated `id` is nullable/optional while the Backend action requires
  it (client always supplies it).
- **Numeric generated enums:** NSwag emits unnamed numeric members for `ChatOperation`,
  `DocumentVisibility`, `TenantType`/statuses, `PlanLimitDimension` (`1..6`), `PlanLimitPeriodType`
  (`1..6`), `PlanLimitSource`, etc.; new UI must map these values explicitly and never rely on enum
  member names.
- **Backend debug `api/test/*`:** present in the generated client and unauthenticated on the
  Backend (Backend R6); do not call or expose from the frontend.

---

## 6. Authentication flow

> **Verification status (Task 1.1, 2026-12-18):** all flows below were verified statically against
> the generated client and Backend `AuthController`, auth DTOs, `ClaimConstants` and
> `JwtTokenService`. Live Swagger/Backend remained unreachable, so no live login/refresh smoke test
> or browser verification was performed. Existing assessment doc `authentication-architecture-assessment.md`
> §3.5 (login 204 / logout failure 200) is stale; the current controller returns 401 envelopes for
> rejected login/refresh/logout (the client maps both 204 and 401 as invalid credentials).

- **Login (`/login`):** calls generated `LoginAsync` (`POST api/auth/login`) with
  `LoginRequest { username, password }`. Success validates the envelope `IsSuccess`/access token,
  stores a `TokenSet`, projects the JWT user and raises `TokensChanged`; state updates before
  navigation to the sanitized local `returnUrl` (default `/home`). Failures map 401 (and legacy
  204) → invalid credentials, 400/403/429/5xx/network/timeout/cancellation to localized messages.
  Password is cleared after submit; double-submit is guarded; authenticated visitors redirect away.
- **Registration (`/register`):** calls generated `RegisterAsync` (`POST api/auth/register`) with
  `RegisterUserRequest { userName, email, password }`; checks the 201 envelope/value; maps
  400/409/429/5xx. The Backend issues **no tokens** on registration, so the page navigates to
  `login?registered=1` (preserving an escaped local `returnUrl`) and requires normal sign-in.
  DataAnnotations validation and localized validation messages are used; double-submit guarded.
- **Token custody:** server memory per circuit (`SessionTokenStore`), mirrored to
  `ProtectedSessionStorage` (encrypted, tab-scoped, key `RagAssistant.Web.Authentication.Tokens`).
  Tokens never reach the browser as cleartext; no tokens in `localStorage` (only non-sensitive
  theme/language keys), cookies, URLs, logs, or `TokenSet.ToString` (masked). Access expiry uses a
  60 s skew; expired refresh tokens are cleared on restore; the state provider treats expired
  refresh tokens as anonymous.
- **State:** `RagAuthenticationStateProvider` (scoped) implements `AuthenticationStateProvider`;
  `CascadingAuthenticationState` + `AuthorizeRouteView` drive routing decisions. `TokensChanged`
  updates the state after login, refresh and logout/failed refresh.
- **HTTP authorization (`AuthenticationHeaderHandler`):**
  - Auth paths `api/auth/login`, `api/auth/refresh`, `api/auth/register`, `api/auth/logout` are
    exempt from bearer attachment/refresh (register added in Task 1.1); other API calls receive a
    single `Authorization: Bearer <token>` (assignment replaces any previous value). `logout-all`
    and `change-password` (not yet used by UI) remain authenticated paths for the future.
  - Proactive refresh when the access token is within the 60 s skew; on HTTP 401 it performs at most
    one forced single-flight refresh and replays the request once if the content can be buffered.
    The handler passes the rejected access token to the store so a concurrent refresh that already
    rotated the pair is reused instead of forcing a second refresh (Task 1.1 fix).
  - `TryClone` clones buffered `StringContent`/`ByteArrayContent`/`JsonContent`/
    `ReadOnlyMemoryContent`, clears default content headers before copying the original content
    headers (Task 1.1 fix), and copies all request headers (including any future tenant header).
    Multipart/streamed bodies cannot be replayed and surface the original 401.
- **Refresh:** single-flight refresh (`SemaphoreSlim` gate + double-check) inside the token store
  using a separate, handler-free named `HttpClient` (`ApiClientNames.Refresh`) and the generated
  `RefreshAsync` client, avoiding a DI cycle. Rotation persists both tokens and raises
  `TokensChanged`. Rejections (`401`/`429`/`5xx` via `ApiException`), network errors, and now
  refresh timeouts (Task 1.1 fix: `TaskCanceledException` returns `null`) cause the store to clear
  memory + persisted storage and return `null`; state becomes anonymous. Caller cancellation is
  rethrown. `TokensChanged` can be raised while the refresh gate is held, so subscribers must not
  synchronously call refresh/clear.
- **Identity:** derived from JWT claims (`AccessTokenReader`), parsed without signature validation
  (display/UI only; the API re-validates). Backend claims `UserId`, `preferred_username`,
  `useremail`, `role` (via `ClaimTypes.Role`), `permission` and `security_stamp` are mapped;
  string and array forms are both accepted. Permissions come from `permission` claims (global only;
  tenant permissions never travel in the token). No `/me` endpoint exists.
- **Route protection:** `[Authorize]` on protected pages; `AuthorizeRouteView` shows `Authorizing`
  until state resolves, then `RedirectToLogin` for anonymous users with an escaped local return URL.
- **Logout:** `LogoutAsync` makes a best-effort `POST api/auth/logout` with the refresh token
  (auth-exempt path, no bearer), then always clears local tokens/persistence and raises state
  change; `MainLayout` navigates to `/login` with replace. Logout-all/change-password are out of
  scope for Task 1.1 and remain unused.
- **Readiness for Task 1.2 (Tenant Context Infrastructure):** both normal and streaming `HttpClient`s
  share the same scoped `AuthenticationHeaderHandler` chain; bearer/proactive refresh/401 replay
  behavior is identical on both; the refresh channel has no auth handler. A tenant context handler
  can extend the shared chain (or the existing handler before send) to attach `X-Tenant-Id`
  selectively for tenant-scoped paths only; cloned replay requests preserve request headers.
  `TokensChanged` is the hook to clear tenant selection on logout/session invalidation. No tenant
  header was added in Task 1.1.

---

## 7. Localization and RTL/LTR

- **Infrastructure (Task 0.2):** .NET localization via `AddLocalization(ResourcesPath = "Resources")`
  and `IStringLocalizer<SharedResources>`.
  - Resource files: `Resources/SharedResources.resx` (neutral / English) and
    `Resources/SharedResources.fa.resx` (Persian). `Localization/SharedResources.cs` is the marker
    type in the root namespace `RagAssistant.Web`.
  - `LocalizationService` (scoped per circuit) owns the selected language (`fa`/`en`), `Direction`
    (`rtl`/`ltr`), `Culture`, and a `Changed` event. Lookups temporarily apply the selected culture
    to the current async flow only (`CultureInfo.CurrentUICulture`), so one circuit never changes
    another user's culture in the server process. Missing keys fall back to the neutral resource
    and then to the key; they never throw.
  - Supported cultures: `fa` (default, `fa-IR`, RTL) and `en` (`en-US`, LTR).
  - Persistence: non-sensitive `localStorage` keys `ragassistant.lang` via
    `wwwroot/js/preferences.js` (not `ProtectedSessionStorage`; no tokens are stored).
  - **Coverage (Task 0.5):** core pages are fully localized through the same resource files:
    Landing (all nav/hero/services/about/testimonials/pricing/footer text), Login and Register
    (labels, placeholders, buttons, validation keys, accessibility labels), Home, Documents (all
    UI text, statuses/descriptions, validation, dialogs, toasts, pagination), Chat (header, sidebar,
    empty state, composer, operation selector, document picker, message/source/typing labels),
    shared layouts (`MainLayout`, `NavMenu`, `PreferencesControls`), `AuthBrand`,
    `RedirectToLogin`, `NotFound`, and `Error`.
  - **Services and validation:** `AuthenticationService`, `RegistrationService`, `DocumentService`,
    and `ChatService` receive the scoped `LocalizationService` and return localized fallback
    messages from the same keys (existing API envelope messages are still surfaced unchanged).
    `DocumentMetadataValidator` accepts `LocalizationService`; `ChatOperationText` maps to resource
    keys; `DocumentFormat.DisplayName` and `ChatDocuments` accept `LocalizationService`.
    `Components/Localization/LocalizedValidationMessage.razor` replaces `<ValidationMessage>` on
    Login/Register; DataAnnotations `ErrorMessage` values are `Validation.*` keys translated by the
    component.
  - **Language refresh:** components that render localized text subscribe to
    `LocalizationService.Changed` (Landing, Login, Register, Documents, Chat already did, Home;
    layouts/routes/NavMenu/PreferencesControls from Task 0.2) and call `StateHasChanged`, so
    switching language updates text, `lang`/`dir`, accessibility labels and directional icons
    without reload.
  - **Remaining untranslated:** the static server-rendered `ReconnectModal` system dialog (rendered
    outside the circuit; stays English), internal helper classes no longer used by UI
    (`AuthenticationMessages`, `DocumentMessages`, `ChatMessages` constants, `DocumentUiText` label
    methods, `DocumentStatusInfo` label/description strings), and technical identifiers/labels
    (`PDF`, `Word`, `Excel`, `CSV`, `AI`, `RagAssistant`).
- **Document direction/lang:** the root `<html>` element carries `lang`/`dir`. `App.razor` defaults
  to `lang="fa" dir="rtl"` and includes a pre-paint inline script that applies the persisted
  language (or `fa`) and theme before first paint. `LocalizationService` keeps the root attributes
  in sync on change via `preferences.js`. Page wrappers no longer hard-code `dir`/`lang`; CSS
  `direction: rtl` overrides were removed from the app shell/auth/documents styles so direction is
  inherited from the root. Chat sets its wrapper `dir`/`lang` from the same `LocalizationService`
  (its `Language` property tracks the service). Code blocks and inline code keep `direction: ltr`.
- Persian and English content coexist; the API returns its own localized messages.
- **Landing LTR mirroring (Task 0.5):** the Persian RTL design is preserved in
  `wwwroot/landing/css/landing-rtl.css` (a few alignments converted to logical `text-align: start`
  / `margin-inline`). When the document direction is `ltr`, `wwwroot/landing/css/landing-ltr.css`
  (loaded after `landing-rtl.css` and included in Landing `<HeadContent>`) restores the template's
  LTR positions: header logo/nav floats, menu trigger, hero margins, button icon margins,
  service/about/pricing decorative shapes, service card radii/hover, testimonial slider offset and
  text alignment, pricing price position, footer column float, Bootstrap `offset-lg-*` columns, and
  mobile logo/nav margins. Directional icons (Landing service arrows, footer subscribe arrow) are
  chosen via `Loc.IsRightToLeft`; Login/Register submit/alt-action SVGs are mirrored with
  `[dir="ltr"] ... { transform: scaleX(-1) }` in `auth.css`. No page markup is duplicated.
- Metadata titles/descriptions are Persian to match the (mostly Persian) page content; `og:locale`
  stays `fa_IR`. Root `lang`/`dir` still updates on language change; landing content direction
  follows it.

---

## 8. Theme implementation

- **Token layer:** `wwwroot/css/theme.css` defines shared CSS custom properties (`--ra-*`) on
  `:root` (light) and `[data-theme="dark"]` (dark): brand colors, surfaces, text, borders, semantic
  status colors, shadows, focus rings, skeleton/scrollbar values, auth backdrop. Bootstrap 5 is
  driven via `data-bs-theme` on the root element (set by the pre-paint script and `applyTheme`).
- **Consumers:** `app.css`, `MainLayout.razor.css`, `NavMenu.razor.css`, `auth.css`,
  `Documents.razor.css`, all `Components/Pages/Chat/*.razor.css`, `ReconnectModal.razor.css`,
  `Login.razor.css`, and the landing customisations consume `--ra-*` (component-local variables
  such as `--app-*`, `--doc-*`, `--chat-*`, `--auth-*` are mapped onto the tokens). Document-type
  badges and the code-block palette intentionally keep fixed brand/dark values.
- **Landing dark theme:** `wwwroot/css/landing-theme.css` provides scoped overrides under
  `[data-theme="dark"] .landing-page ...` for the third-party template surfaces/text.
- **State/persistence:** `Preferences/ThemeService.cs` (scoped per circuit) holds `Theme`
  (`light`/`dark`), raises `Changed`, and initialises once per circuit from `localStorage`
  (`ragassistant.theme`) or the browser `prefers-color-scheme` when no explicit choice is stored.
  A system preference is not persisted until the user toggles. `wwwroot/js/preferences.js` reads/
  writes the keys, applies `data-theme`/`data-bs-theme`, listens for system scheme changes while no
  explicit preference exists, and interacts with the DOM only through small, non-token functions.
- **No-flash:** the inline script in `App.razor` applies theme and language before CSS paint; it
  runs before the application circuit starts.
- **No new packages** were added for theming or localization.

---

## 9. SEO and rendering strategy

### 9.1 Rendering model and limitations

- **Initial `GET /` HTML (Task 0.4):** the server response now contains the Landing page body:
  hero `h1`, product description, navigation and login/CTA links, feature sections, pricing/testimonial
  sections, footer, Landing stylesheet links and all Task 0.3 head metadata. The Landing island is
  still hydrated with Interactive Server (theme/language controls, JS animations/mobile menu) and the
  static fallback CSS keeps `.wow` elements visible and auto-hides the preloader without JS.
- **Other routes:** Interactive Server with prerendering disabled → the HTTP response contains the
  shell plus server-rendered SEO metadata; page body content (login/register/documents/chat/home)
  renders after the circuit starts. These pages are `noindex` or authenticated, so this does not
  affect public indexing.
- **Document head metadata:** Task 0.3 renders route metadata (title, description, robots, canonical,
  Open Graph) directly in the static document head in `App.razor`, using the request path via
  `IHttpContextAccessor`. Task 0.4 keeps this unchanged and avoids duplicate tags (verified one
  `<title>`, description, robots/OG occurrence as applicable).
- **Client-side navigation:** Blazor page components do not use `<PageTitle>`/`<HeadContent>` for
  metadata (Landing/Login/Register keep `<HeadContent>` stylesheet links). On routed pages the
  no-markup `SeoHeadUpdater` component (rendered inside `Routes.razor`, interactive) listens to
  `NavigationManager.LocationChanged` and calls `window.ragSeo.apply` (`wwwroot/js/seo.js`) to update
  the existing head elements in place. On the initial prerendered `/` there is no Router mounted;
  Login CTAs force full-page navigation (`data-enhance-nav="false"`) and head metadata comes from
  the server-rendered head.
- **No duplicate content:** the initial `/` renders either the landing island or `Routes`, never
  both. When Landing is later reached via client-side routing, the Router renders it normally once.
- **Remaining limitations:** other public-ish pages are `noindex`, so no server-rendered content is
  required for SEO today. If future public routes are added, each needs an explicit prerender/static
  decision; global prerendering is still avoided because auth restoration requires JS interop.
  Client-side hydration/navigation behavior was verified by code inspection and HTTP/HTML checks,
  not browser automation.

### 9.2 Metadata handling

- `Seo/SeoCatalog.cs` is the single source of truth: path → `SeoPageMetadata` (`Title`,
  `Description`, `Robots`, `Indexable`, `IncludeOpenGraph`). `SeoCatalog.Resolve` normalizes the
  path (query/fragment stripped, trailing slash removed, case-insensitive match) and falls back to
  `Unknown` (`noindex, nofollow`).
- `Seo/SeoService.cs` (singleton) reads `Seo:PublicBaseUrl` from configuration via `SeoOptions`.
  Only an absolute `http`/`https` URL is accepted; otherwise a warning is logged and the base URL is
  treated as unset.
- **Landing `/`:** unique Persian title, meta description, `og:type=website`, `og:site_name`,
  `og:title`, `og:description`, `og:locale=fa_IR`. `link rel="canonical"` and `og:url` are emitted
  **only** when `Seo:PublicBaseUrl` is configured. **No `og:image`** is emitted because no suitable
  existing social image (1200×630 or similar) exists; only a small `favicon.png` and template
  assets are present.
- **Login/Register:** unique titles and descriptions, `meta name="robots" content="noindex, follow"`,
  no canonical / Open Graph.
- **Authenticated pages** (`/home`, `/chat`, `/documents`, `/counter`, `/weather`) and system pages
  (`/not-found`, `/Error`): `noindex, nofollow`, no descriptions/canonical/OG, no user-specific
  metadata. Unknown paths fall back to `noindex, nofollow`.
- Metadata is Persian to match the current Persian page content (localization of page content is
  still incomplete); `og:locale` is `fa_IR`. Root `lang`/`dir` continue to be managed by Task 0.2.

### 9.3 robots.txt and sitemap

- `wwwroot/robots.txt`: allows `/`, disallows authenticated/system routes (`/home`, `/chat`,
  `/documents`, `/counter`, `/weather`, `/not-found`, `/Error`), and intentionally leaves `/login`
  and `/register` crawlable so crawlers can read their `noindex` directives. It is not access
  control. The `Sitemap:` line is left as a commented placeholder because the absolute domain is
  not configured by default; add `Sitemap: https://<domain>/sitemap.xml` after configuring
  `Seo:PublicBaseUrl`.
- `/sitemap.xml` (minimal endpoint in `Program.cs`): when `Seo:PublicBaseUrl` is configured,
  returns `application/xml` with absolute URLs for `SeoCatalog.Pages.Where(Indexable)` — currently
  only `/`. Authenticated pages, Login/Register and user-specific URLs are never included. When
  the base URL is unset, returns HTTP 503 with a plain-text explanation instead of publishing an
  incorrect sitemap.
- **Configuration:** `appsettings.json` contains `"Seo": { "PublicBaseUrl": "" }`. No production
  domain is committed.

### 9.4 Public / private boundary summary

| Category | Routes | Metadata |
|---|---|---|
| Public, indexable | `/` | title, description, OG, canonical/og:url only when `Seo:PublicBaseUrl` set; in sitemap when configured |
| Public auth pages, `noindex` | `/login`, `/register` | unique title/description, `noindex, follow`; not in sitemap; not disallowed in robots.txt |
| Private (auth required) | `/home`, `/chat`, `/documents`, `/counter`, `/weather` | `noindex, nofollow`; disallowed in robots.txt; not in sitemap |
| System | `/not-found`, `/Error`, unknown paths | `noindex, nofollow`; disallowed/fallback |

Any SEO change must first evaluate the rendering constraint (§2) and be approved; see
`FRONTEND_RULES.md` §5.

---

## 10. Existing documentation (preserved)

The following assessment documents exist under `RagAssistant.Web/docs/` and are preserved as
historical/technical references:

- `authentication-architecture-assessment.md`
- `documents-page-assessment.md`
- `chat-architecture-assessment.md`

These describe earlier phases (including a test project that has since been deleted). They are
**not** the active rules/progress documents; the active ones live under `Docs/Ai/` and `Docs/`.
