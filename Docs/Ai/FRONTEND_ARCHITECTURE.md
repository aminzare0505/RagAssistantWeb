# RagAssistant Frontend — Architecture

> **Status:** As-built baseline captured 2026-12-14 (Task 0.1); updated 2026-12-18 (Task 0.2:
> theme and localization infrastructure; Task 0.3: public SEO baseline; Task 0.4: landing-page
> server prerendering; Task 0.5: complete core-page localization and landing LTR mirroring;
> Task 1.0: backend API contract/integration assessment and roadmap — documentation only, no code
> changes; Task 1.1: authentication/session verification and targeted reliability fixes — see §6;
> Task 1.2: tenant context, workspace selection, header propagation and live integration — see §5.5;
> Task 1.3: complete document management, upload adapter, visibility/filters and picker integration
> — see §5.7; Task 1.4: Account/Workspace, Organization/Members and Plan/Usage pages, services,
> Jalali formatting and test environment provisioning — see §5.8; Task 1.5: Chat workflow fixes,
> cancellation/stale-turn guards, source rendering and document-scope messaging — see §5.9).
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
   │  ├─ Documents/                         document service, upload adapter, visibility/format/status helpers, catalog notifier, validation, strings
   │  ├─ Account/                           account/organization/plan-usage services, result/error mapping, AccountFormat (labels, bytes, Jalali/Gregorian dates)
   │  ├─ Localization/                      LocalizationService, DI extension, SharedResources marker
   │  ├─ Preferences/                       ThemeService, DI extension
   │  ├─ Seo/                               SeoOptions, SeoService, SeoCatalog, SeoPageMetadata, DI extension
   │  ├─ Tenancy/                           ITenantContext/TenantContextService, TenantSelectionState, classifier, workspace display/result types, DI extension
   │  ├─ Resources/                         SharedResources.resx (neutral/en), SharedResources.fa.resx
   │  ├─ Components/
   │  │  ├─ App.razor                       HTML document host, server-rendered SEO head, pre-paint theme/lang script, landing-only prerender branch
   │  │  ├─ Routes.razor                    Router + AuthorizeRouteView + SeoHeadUpdater
   │  │  ├─ _Imports.razor
   │  │  ├─ Authentication/                 AuthBrand, RedirectToLogin
   │  │  ├─ Layout/                         MainLayout, EmptyLayout, LandingLayout, NavMenu, PreferencesControls, WorkspaceSwitcher, WorkspaceStatePanel, ReconnectModal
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
4. `AddRagAssistantTenancy()` — scoped `TenantSelectionState`/`ITenantSelection` and `ITenantContext`/`TenantContextService`
5. `AddScoped<IAccountService, AccountService>()`, `AddScoped<IOrganizationService, OrganizationService>()`, `AddScoped<IPlanUsageService, PlanUsageService>()`
6. `AddScoped<IDocumentUploadApi, DocumentUploadApi>()`, `AddScoped<IDocumentCatalogNotifier, DocumentCatalogNotifier>()`, `AddScoped<IDocumentService, DocumentService>()`
7. `AddScoped<IChatService, ChatService>()`
8. `AddRagAssistantTheme()` — circuit-scoped `ThemeService`
9. `AddRagAssistantLocalization()` — `AddLocalization(ResourcesPath = "Resources")` + scoped `LocalizationService`
10. `AddHttpContextAccessor()` + `AddRagAssistantSeo(builder.Configuration)` — binds `Seo:*` and registers singleton `SeoService`
11. `UseExceptionHandler("/Error")` + `UseHsts()` (non-Development only)
12. `UseStatusCodePagesWithReExecute("/not-found")`
13. `UseHttpsRedirection()`, `UseAntiforgery()`, `MapStaticAssets()`
14. `MapRazorComponents<App>().AddInteractiveServerRenderMode().AllowAnonymous()`
15. `MapGet("/sitemap.xml", ...)` — XML sitemap when `Seo:PublicBaseUrl` is configured; HTTP 503 with an explanatory plain-text body otherwise

---

## 3. Pages and routes

| Route | Component | Layout | Access | Notes |
|---|---|---|---|---|
| `/` | `Pages/Landing.razor` | `LandingLayout` | Public | Marketing/landing page; Persian RTL; indexable; **prerendered on initial request** (landing-only island) with server HTML content/head; loads landing CSS/JS |
| `/login` | `Pages/Login.razor` | `EmptyLayout` | Public | Sign-in; `noindex, follow`; `returnUrl` support |
| `/register` | `Pages/Register.razor` | `EmptyLayout` | Public | Registration; `noindex, follow`; redirects to login with `registered=1` |
| `/home` | `Pages/Home.razor` | `MainLayout` | `[Authorize]` | Signed-in landing; shows roles/permissions |
| `/documents` | `Pages/Documents.razor` | `MainLayout` | `[Authorize]` + workspace gate | Document management (list/upload/edit/delete/dialogs); gated by active workspace selection |
| `/chat` | `Pages/Chat/Chat.razor` | `MainLayout` | `[Authorize]` + workspace gate | RAG chat with SSE streaming; gated by active workspace selection |
| `/account` | `Pages/Account.razor` | `MainLayout` | `[Authorize]` | Signed-in identity, active/available workspaces, switch action, create organization form; noindex |
| `/organization` | `Pages/Organization.razor` | `MainLayout` | `[Authorize]` | Active organization summary, member list/add/remove and conditional role editing; uses `WorkspaceStatePanel` when no workspace; noindex |
| `/usage` | `Pages/Usage.razor` | `MainLayout` | `[Authorize]` | Subscription dashboard (plan/type/state/dates/billing period/source/latest purchase), serviceability, six quota dimensions with percentage/exhausted states and Jalali dates; uses `WorkspaceStatePanel` when no workspace; noindex |
| `/plans` | `Pages/Plans.razor` | `MainLayout` | `[Authorize]` + workspace gate | Live plan catalog, plan comparison, default/current highlighting, Free/Paid confirmation + simulated Mock Payment purchase workflow, Demo plan information, workspace owner gating; uses `WorkspaceStatePanel` when no workspace; noindex |
| `/counter` | `Pages/Counter.razor` | `MainLayout` | `[Authorize]` | Template page (legacy) |
| `/weather` | `Pages/Weather.razor` | `MainLayout` | `[Authorize]` | Template page (legacy) |
| `/not-found` | `Pages/NotFound.razor` | `MainLayout` | Public | Status-code re-execute target |
| `/Error` | `Pages/Error.razor` | default | Public | Exception handler target |

Unknown routes render `Pages/NotFound` (set as `NotFoundPage` on the `Router`).

> **Workspace UI (Task 1.2) and management pages (Task 1.4):** workspace selection/switching is in
> the `MainLayout` header; `/documents` and `/chat` are gated by `MainLayout` until a workspace is
> selected. `/account`, `/organization` and `/usage` are authenticated pages added in Task 1.4;
> `/organization` and `/usage` render `WorkspaceStatePanel` when no workspace is active.
> **Task 1.8** added `/plans` (also uses `WorkspaceStatePanel` when no workspace) and expanded
> `/usage` with the subscription dashboard and six-dimension quota UX.
> **Not yet implemented:** account security (change password/logout all), platform plan/role/user
> administration screens, and organization settings (Backend has no such endpoints). Any new
> private route must also be added to `SeoCatalog`, `robots.txt` and localization resources per
> `FRONTEND_RULES.md`.

---

## 4. Layouts and shared components

- **`MainLayout`** — authenticated shell: header with brand, `NavMenu`, `PreferencesControls`,
  `WorkspaceSwitcher` + user chip/sign-out (via `AuthorizeView`), `<main>` content, `#blazor-error-ui`.
  Loads workspaces after authentication (`ITenantContext.EnsureLoadedAsync`), subscribes to
  `ITenantContext.Changed` and `NavigationManager.LocationChanged`, and gates `/documents` and
  `/chat` with `WorkspaceStatePanel` when no workspace is active while Home/legacy pages remain
  accessible. Does not set `dir`/`lang`; direction/language come from the document root.
- **`EmptyLayout`** — anonymous shell used by Login/Register; renders `PreferencesControls` in a
  fixed top corner (`EmptyLayout.razor.css`).
- **`LandingLayout`** — wraps the landing page; own `#blazor-error-ui`; inherits document direction.
  On the initial `/` request `App.razor` renders it statically around the prerendered interactive
  `<Landing>` island via its `Body` parameter; when Landing is opened through the Router it is
  applied by the Router as usual.
- **`PreferencesControls`** (`Components/Layout/PreferencesControls.razor` + scoped CSS) — shared
  accessible theme toggle and language selector; injected into MainLayout, Landing navigation, and
  EmptyLayout. Subscribes to `ThemeService.Changed` and `LocalizationService.Changed`.
- **`WorkspaceSwitcher`** (`Components/Layout/WorkspaceSwitcher.razor` + scoped CSS) — header
  workspace selector with loading/error/empty/active states; selecting calls
  `ITenantContext.SelectAsync`. Shown only for authenticated users.
- **`WorkspaceStatePanel`** (`Components/Layout/WorkspaceStatePanel.razor` + scoped CSS) — full
  content-area state for loading, load error + retry, no workspace, or workspace selection list
  (name/type/owner) used by the MainLayout route gate.
- **`NavMenu`** — primary navigation: Home, Chat, Documents, Account, Organization, Plan & Usage
  (inline SVG icons, localized labels, responsive compact spacing). Workspace selection lives in
  the header (`WorkspaceSwitcher`). Tasks 1.4 added the three management pages under
  `Components/Pages/` (not shared components); no account-security page exists yet.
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
- Operations used by the app include auth (login/refresh/register/logout), workspace discovery
  (`WorkspacesAsync`, Task 1.2), documents (list/details/update/delete via generated client; upload
  via `IDocumentUploadApi`, Task 1.3), chat (list/details/stream), account/organization/usage
  (`TenantsAsync`, `MembersGETAsync`/`POST`/`DELETE`, `RolesPUT2Async`, `RolesGETAsync` for the
  role catalog, `Limits2Async`, `UsageAsync`; Task 1.4), and plans/purchases/subscription
  (`PlansGETAsync` → `GET api/account/plans`; `PurchasesPOSTAsync` → `POST api/account/purchases`;
  `PurchasesGETAsync` → `GET api/account/purchases/{id}`; `SubscriptionGETAsync` →
  `GET api/account/workspaces/current/subscription`; Task 1.8). Chat streaming uses a custom SSE
  client because the generated `ChatStreamAsync` discards the response body.
- **Task 1.8 contract check:** the generated client already contained the Task 1.6/1.7 plan,
  purchase, subscription and `QuotaExceededDetail` DTOs/operations; live Swagger at
  `https://localhost:7189/swagger/v1/swagger.json` was compared with the generated operations and
  no regeneration or generated-file edits were required.
- **Generated operations not used by the app:** `DocumentsPOSTAsync` (replaced by the upload
  adapter, §5.7), `CurrentAsync` (workspace selection is validated against the workspace list),
  account security (`LogoutAllAsync`, `ChangePasswordAsync`), platform plans/limits/subscriptions/
  overrides, roles create/update/delete/permissions administration, users administration, and the
  backend debug `api/test/*` methods. The generated client is the API contract reference; never
  manually edit it. See §5.4–§5.8.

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
| `IDocumentService` → `DocumentService` | scoped | Document use cases: generated list/details/update/delete + upload adapter; envelope/error mapping to `DocumentResult`; visibility validation; catalog notifications |
| `IDocumentUploadApi` → `DocumentUploadApi` | scoped | Upload-only multipart adapter (`POST api/documents`) over the shared `CircuitHttpClient` pipeline; parses the confirmed anonymous 200 envelope; no generated-file edits |
| `IDocumentCatalogNotifier` → `DocumentCatalogNotifier` | scoped | Circuit-local `DocumentsChanged` signal fired after successful document upload/update/delete; Chat picker refreshes safely |
| `IChatService` → `ChatService` | scoped | Paged reads via `IClient`; answers via `IChatStreamingClient` |
| `IAuthenticationService` → `AuthenticationService` | scoped | Login/logout/refresh/current user; error mapping |
| `IRegistrationService` → `RegistrationService` | scoped | Registration use case |
| `IChatStreamingClient` → `ChatStreamingClient` | scoped | SSE streaming over the streaming `HttpClient` |
| `ITenantContext` → `TenantContextService` | scoped | Workspace discovery/validation, active workspace selection, selection version, change events, session cleanup |
| `ITenantSelection` → `TenantSelectionState` | scoped | Minimal active tenant GUID read by the HTTP handler (breaks DI cycle); updated only by `TenantContextService` |
| `IAccountService` → `AccountService` | scoped | Create-organization use case (`POST api/tenants`) with local name validation and error mapping |
| `IOrganizationService` → `OrganizationService` | scoped | Member list/add/role-replace/remove and assignable-role catalog (GET roles filtered to Backend tenant-role policy); localized error mapping |
| `IPlanUsageService` → `PlanUsageService` | scoped | Tenant limits (`Limits2Async`) and usage (`UsageAsync`) reads with error/quota mapping |
| `ISubscriptionService` → `SubscriptionService` | scoped | Plan catalog (`PlansGETAsync`), workspace subscription (`SubscriptionGETAsync`), purchase (`PurchasesPOSTAsync`), purchase details (`PurchasesGETAsync`) with local validation, envelope/exception/quota mapping |
| `ISubscriptionNotifier` → `SubscriptionNotifier` | scoped | Circuit-local `Changed` signal fired after a successful activation/purchase; Usage reloads subscription/limits/usage |
| `WorkspaceRoles` / `AccountFormat` / `QuotaExceededParser` | static | Organization/role helpers; display formatting (labels, plan/subscription/purchase/period/bytes/counts, Jalali/Gregorian Asia/Tehran dates); structured quota JSON parsing from Backend envelopes/exceptions |

No component performs HTTP directly; components call services.

### 5.4 Backend API contract status (Task 1.0 assessment)

- **Contract sources:** generated NSwag client + targeted Backend controllers/middleware/DTOs/docs.
  Live Swagger at `https://localhost:7189/swagger/v1/swagger.json` was **unreachable** during the
  Task 1.0 assessment; it was **reachable in Task 1.2** and used to verify all 51 path/method
  operations and the workspace DTO (`UserWorkspaceModel.TenantPublicId` is generated as `Guid`).
  See `FRONTEND_PROGRESS.md` §"Backend integration assessment (Task 1.0)" and §"Tenant Context &
  Workspace Integration (Task 1.2)" for the capability mapping, roadmap and live verification table.
- **Tenant-aware API shift:** all document routes (`api/documents*`), all chat routes
  (`api/Chat/*`), current workspace (`api/account/workspaces/current`), limits/usage
  (`api/account/workspaces/current/limits`, `.../usage`), current subscription
  (`api/account/workspaces/current/subscription`), purchases (`api/account/purchases`,
  `api/account/purchases/{id}`) and organization member routes
  (`api/tenants/current/members*`) require the **`X-Tenant-Id`** header carrying the workspace
  `PublicId` (GUID). Missing/malformed selection → `400`; unusable/foreign workspace → `404`.
- **Tenant-independent API surface:** `api/auth/*`, `GET api/account/plans` (Task 1.8),
  `GET api/account/workspaces` (discovery), `POST api/tenants` (create organization),
  `api/platform/*`, `api/roles`, `api/permissions`, `api/users` and debug `api/test/*`. A present
  header is still resolved on these routes, so do not send a stale selection to them.
  `TenantRequestClassifier` classifies `GET api/account/plans` as tenant-independent and
  `api/account/purchases*`/`api/account/workspaces/current*` as tenant-required.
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

### 5.5 Tenant context and workspace integration (implemented in Task 1.2)

- **DI/cycle-free state:** `TenantSelectionState : ITenantSelection` is a scoped, dependency-free
  holder of `Guid? ActiveTenantPublicId`. `TenantContextService : ITenantContext` depends on
  `IClient`, `ITokenStore`, `IAccessTokenReader`, `TenantSelectionState`, `LocalizationService` and
  `ILogger`; `AuthenticationHeaderHandler` depends only on `ITenantSelection` (plus `ITokenStore`),
  avoiding the `IClient → handler → ITenantContext → IClient` cycle.
- **Workspace lifecycle:** `MainLayout` triggers `EnsureLoadedAsync` after authentication;
  `GET api/account/workspaces` (tenant-independent) returns active memberships. Only non-empty
  GUID `TenantPublicId` entries are kept. `TenantContextService` exposes `Status`
  (`NotLoaded/Loading/Loaded/Failed`), `Workspaces`, `ActiveWorkspace`, `ActiveTenantPublicId`,
  `ErrorMessage`, `SelectionVersion`, `Changed` and `ActiveWorkspaceChanged`.
  - Existing selection is retained only if still in the refreshed list (reference updated).
  - If no selection remains: exactly one verified workspace is auto-selected; zero/multiple remain
    unselected until the user chooses (no arbitrary/Personal default).
  - `SelectAsync(guid)` validates membership in the loaded list before changing selection and
    increments `SelectionVersion`; `ClearSelection()` clears it; no switch API is called.
  - Selection is circuit/tab-scoped in memory only (no URL/browser storage). On every request the
    handler reads the current GUID. On logout or identity change (`TokensChanged`, failed refresh
    clearing tokens), `TenantContextService` synchronously clears workspaces/active selection,
    increments the version and notifies; it never calls refresh/clear synchronously from the event.
- **Request classification (`TenantRequestClassifier`)** is evaluated in `AuthenticationHeaderHandler`
  for every request (path normalized to `api/...`, method + exact/child matching):
  - **Tenant-independent:** `api/auth/*`; `GET api/account/workspaces`; `POST api/tenants`;
    `api/test*`; `api/platform*`; `api/roles*`; `api/permissions*`; `api/users*`. Existing
    `X-Tenant-Id` is removed; no selection is required.
  - **Tenant-required:** `api/documents*`; `api/Chat*`;
    `api/account/workspaces/current` and descendants (`limits`, `usage`);
    `api/tenants/current/members*`. The handler removes any existing `X-Tenant-Id` and adds the
    current workspace GUID; if none is selected it throws `TenantContextRequiredException` before
    token refresh/send (`DocumentService`/`ChatService` map it to `Workspace.Msg.SelectionRequired`).
  - **Unclassified:** any other path/method throws `InvalidOperationException` before send
    (fail-closed). All 51 current Swagger operations are covered (36 independent / 15 required).
- **Normal and streaming clients:** both `HttpClient`s from `CircuitHttpClient` share the same
  `AuthenticationHeaderHandler` chain. The tenant header is applied before send on the streaming
  SSE request, and `TryClone` copies request headers so a 401 refresh replay retains the original
  request's tenant header. `ChatStreamingClient` SSE parsing/cancellation is unchanged.
- **Workspace UI & gating:** `WorkspaceSwitcher` in the `MainLayout` header handles loading,
  error/retry, empty, placeholder and active selection states. `MainLayout` subscribes to
  `ITenantContext.Changed`/`LocationChanged` and renders `WorkspaceStatePanel` instead of `@Body`
  for `/documents` and `/chat` when no workspace is active: panel states are loading, error with
  retry, no-workspace explanation with refresh, or workspace choice cards. Home/legacy pages and
  logout/header controls remain usable with no workspace (tenant-independent operations are not
  blocked). A single workspace is auto-selected on load; multiple require a choice.
- **Cache isolation and stale-response safety:** Documents, Chat and `ChatDocumentPicker` subscribe
  to `ActiveWorkspaceChanged`; on change they cancel in-flight list/search/stream work, clear
  documents/conversations/messages/details/source-name map/selected documents/picker cache,
  reset paging/errors/dialogs and reload under the new workspace. Selection/load versions guard
  async continuations so responses started for workspace A cannot overwrite workspace B; the chat
  stream cancellation/finally guards only reset state if the stream owns the current CTS and the
  workspace version is unchanged. `ChatDocumentPicker.LoadAsync` and the picker panel reset on
  workspace change. No limits/usage/member caches exist yet.
- **Live verification (Task 1.2):** Backend+Swagger reachable at `https://localhost:7189`; login,
  workspace discovery (one Personal workspace), current workspace with header, missing-header 400,
  foreign-GUID 404, documents listing, chat listing, limits/usage, ChatStream header acceptance via
  empty-history validation, and logout/refresh revocation were verified live. Multi-workspace UI
  switching, browser session restore and actual SSE streaming were not live-executed (documented in
  `FRONTEND_PROGRESS.md` Task 1.2 verification table).

### 5.6 Known contract mismatches (Task 1.0; document status updated in Task 1.3)

- **`DocumentsPOSTAsync` (resolved via adapter, Task 1.3):** live Swagger/Backend still has nullable
  optional multipart fields, no 200 response schema, and the anonymous `200 { isSuccess, message,
  id, errors }` envelope (200 on application failure), while the generated method still throws on
  null form args and returns `Task`. NSwag regeneration cannot safely fix it (no response schema;
  would regenerate identical upload method with churn). `DocumentService.UploadAsync` now uses the
  upload-only adapter (`IDocumentUploadApi`, §5.7); the generated upload method is unused and
  unmodified. The previous null-argument call and `CS8625` warning are gone.
- **`UpdateDocumentRequest.Visibility` (resolved in usage, Task 1.3):** Backend still accepts
  nullable visibility (null preserves; 0 invalid) and generated DTO remains non-nullable
  `DocumentVisibility` default `0`. `DocumentService.UpdateMetadataAsync` now requires a valid
  1/2 visibility and always sets it explicitly (preserving the existing effective value when
  unchanged), so update never sends `0`; list/details/edit render/edit actual visibility.
- **Generated upload form fields (existing residual):** generated `collectionName` is still
  required even though Backend treats it optional; upload adapter omits it when empty. Swagger
  still lacks nullable update visibility; proposed Backend API schema/response improvements are
  documented in `FRONTEND_PROGRESS.md` Task 1.3 but not applied (no Backend changes).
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

### 5.7 Document management architecture (Task 1.3)

- **Service layer:** `IDocumentService` (`DocumentService`) keeps the UI free of HTTP details:
  - `GetDocumentsAsync(search, page, pageSize)` and `GetDocumentAsync(id)` call generated
    `DocumentsGETAsync`/`GetByIdAsync` (tenant-scoped via `AuthenticationHeaderHandler`).
  - `UpdateMetadataAsync(id, type, fileName, collectionName, sizeInBytes, visibility)` validates
    visibility (1/2), maps fields into generated `UpdateDocumentRequest` with explicit valid
    visibility (existing value when unchanged), calls `DocumentsPUTAsync`, notifies the catalog.
  - `DeleteAsync(id)` calls `DocumentsDELETEAsync`, preserves backend success message, notifies.
  - `UploadAsync(DocumentUpload)` validates visibility, calls `IDocumentUploadApi`, maps the
    application/HTTP result to `DocumentResult<DocumentUploadReceipt>` (ID + backend message),
    notifies catalog on success.
  - All results map through shared `MapHttpFailure` (400 validation, 401 session expired, 403
    forbidden, 404 not found, 409 conflict with backend message, 5xx server, default message/errors)
    and transport/timeout/cancellation/tenant-required mappings. No file names/content are logged.
- **Upload flow/adapter:** `DocumentUploadApi` injects the same scoped `CircuitHttpClient` used by
  the generated API client, so authentication, proactive refresh, 401 replay (buffered body limits
  apply) and selective `X-Tenant-Id` are identical and no parallel HTTP/auth architecture exists.
  It builds `MultipartFormDataContent` with exact Swagger field names/order-independent values:
  `Type` (numeric 1..5), `FileName`, optional `CollectionName` (omitted when empty), `SizeInBytes`,
  `Visibility` (1/2), `File` (real stream wrapped in a non-disposing stream so caller ownership is
  preserved; filename; content-type fallback `application/octet-stream`). It accepts caller
  cancellation; `using` disposes only its own content wrapper/request/response. Response parsing:
  - 2xx JSON envelope → `isSuccess=true` with `id > 0` returns success(ID, message); malformed or
    missing id returns `InvalidResponse`; `isSuccess=false` returns application failure with
    message/errors (HTTP 200).
  - Non-2xx parses `message/detail/title` and `errors` (array/object ProblemDetails) for mapping.
  - Transport/cancellation exceptions propagate to `DocumentService.SendAsync` exception mapping.
  - UI shows indeterminate busy state (no reliable byte progress), prevents duplicate submits,
    supports cancel via CTS (also canceled on workspace switch/dispose), validates type/size
    (100 MB browser/system-max guard; backend plan limit authoritative) and shows backend message
    + ID with an explicit queued-processing note (never claims indexed).
- **Visibility mapping:** `DocumentVisibilityInfo` centralizes numeric contract mapping
  (`Private=1`, `Organization=2`), validation (`TryFromValue`, never 0), effective fallback for
  display (`Effective` defaults unknown to Private; backend returns valid values), localized labels/
  descriptions and CSS classes. Upload defaults Private; Organization option disabled with hint in
  Personal workspaces; edit preserves effective visibility and only offers Organization in
  Organization workspaces; list/details/picker display returned visibility. Backend remains the
  authorization authority.
- **Listing/search/filtering/pagination:** server supports only `search` (file name), `page`,
  `pageSize`; UI keeps server search + pagination, adds client-side status/type/visibility filters
  over the currently loaded page only (resets page to 1 and reloads server search page 1 on filter
  change; shows filtered count on page + server total + explicit scope hint + filtered-empty state).
  No fake server filters. `DocumentService` calls are tenant-scoped; selection/load versions and
  cancellation discard outdated workspace/search responses; workspace switch resets filters,
  search, page, dialogs and upload CTS.
- **Details/edit/delete:** details dialog refreshes via `GetDocumentAsync` and displays visibility;
  edit dialog edits fileName/collectionName/visibility only (type/size read-only preserved),
  validates metadata + visibility, reports backend errors, refreshes list; delete confirms, maps
  403/404/409/5xx, uses backend success message, refreshes list and adjusts page. Processing status
  is displayed from real `FileStatus`; no reindex endpoint exists (not fabricated).
- **Chat picker integration:** `ChatDocuments` keeps eligibility to status 2 Indexed / 5 Processed
  and adds visibility labels/CSS; picker displays name, type, status, visibility in items and
  visibility in selected chips, preserves multi-select and streaming untouched, resets on workspace
  change with version/catalog guards, refreshes open/closed cache on `IDocumentCatalogNotifier`
  events (upload/update/delete), and offers Load More when the current page has no eligible docs
  but server pages remain.
- **Live verification (Task 1.3):** Swagger/Backend reachable; login, tenant document list 200
  (empty), missing-tenant 400, search 200, missing-id GET/PUT/DELETE 404, and upload multipart
  request acceptance reaching the Backend limits gate with the confirmed 200 failure envelope were
  verified live. Upload success/update/delete on real documents and Organization visibility live
  checks were blocked (workspace document limits unavailable / no documents / Personal workspace
  only); no test document/user/org was created. See `FRONTEND_PROGRESS.md` Task 1.3 table.

### 5.8 Account, organization, members and usage architecture (Task 1.4)

- **Account/workspace page (`/account`)**: reads identity from `IAuthenticationService.GetCurrentUserAsync`
  (JWT projection: user ID, username, optional email, global roles/permissions) and uses
  `ITenantContext` for `Workspaces`, `ActiveWorkspace`, status/error, `RefreshAsync` and
  `SelectAsync` (no parallel tenant mechanism). `AccountService.CreateOrganizationAsync` validates
  trimmed/collapsed name (3–200 chars, no control chars), calls `TenantsAsync` (tenant-independent
  `POST api/tenants`), maps envelope/API/transport errors, and the page refreshes `ITenantContext`
  then selects the returned `TenantPublicId`. No rename/archive/delete controls exist because the
  Backend has no such endpoints.
- **Organization/member page (`/organization`)**: requires an active Organization workspace
  (`WorkspaceRoles.IsOrganization`); Personal workspaces show an explanation and no member API
  call. Management visibility uses `WorkspaceRoles.CanManageMembers` = Organization workspace with
  the `organization_owner` membership role. This matches the current Backend tenant-permission
  policy (only `organization_owner` can hold `members.view`/`members.manage`; custom tenant roles
  cannot receive tenant permissions, and effective tenant permissions are not exposed). The
  Backend remains authoritative: unexpected 403 renders permission-denied; backend messages are
  shown for 400/404/409, localized messages for auth/5xx/transport.
  - **Load flow:** on init/workspace change/refresh, runs `MembersGETAsync` and `RolesGETAsync`
    (`page=1, pageSize=100, isActive=true`) concurrently with a per-load CTS + selection/load
    version. `RolesGETAsync` requires global `roles.read`, so tenant managers get 403: members still
    render, role editing is disabled, and an explicit localized explanation is shown. Assignable
    roles mirror `TenantRoleAssignmentPolicy` (active, exclude `admin`, allow `user`,
    `organization_owner`, custom non-admin roles). Role catalog is global (not tenant-scoped);
    failures are treated as unavailable, not as empty.
  - **Add member:** numeric internal user ID input + optional assignable-role checkboxes; when no
    roles are selected `RoleIds` is omitted so the Backend applies the default `user` role; no fake
    email invitation/user search exists. Calls `MembersPOSTAsync`; mutation guarded by workspace
    version; success shows the Backend message/notice and reloads members.
  - **Role edit:** available only when the catalog loaded; maps current role names to role IDs,
    requires at least one selected role, calls `RolesPUT2Async` (replace) and reloads. Disabled for
    owner membership, self membership, or unavailable catalog.
  - **Remove member:** inline `role="alertdialog"` confirmation, calls `MembersDELETEAsync`, reloads.
    Hidden for owner/self memberships (owner removal protected/self safety; Backend still enforces).
    Missing member maps 404 message; permission errors map 403.
  - **Workspace switch/session cleanup:** subscribes `ActiveWorkspaceChanged`, `Changed`, `Loc.Changed`;
    cancels load CTS, increments load version, clears members/roles/forms/errors/dialogs, discards
    stale responses, and reloads only if the new workspace is an Organization workspace with the
    management role. Logout/session invalidation clears tenant context and the page stops/clears.
- **Plan/usage page (`/usage`)**: requires active workspace (`WorkspaceStatePanel` when none); on
  init/workspace change/refresh calls `Limits2Async` + `UsageAsync` concurrently with CTS and
  selection/version guards; partial failures render per-endpoint errors while still showing loaded
  data. Displays only returned data:
  - Plan name/code (or “No serviceable plan configured”), serviceability badge, source label
    (Unavailable/Default/Plan/DemoPlan/TenantOverride), validity/period dates only when non-null,
    unserviceable explanation, and “plan changes managed internally / no payment” note.
  - Canonical six dimensions (`MaxDocuments=1`, `MaxFileSizeBytes=2`, `MaxTotalStorageBytes=3`,
    `MaxMembers=4`, `MaxChatMessages=5`, `MaxDocumentUploads=6`). Usage dimensions are primary rows;
    limits-only rows are used when usage lacks a dimension; missing dimensions render unavailable.
    `0`/non-positive or `IsServiceable=false` is treated as **unavailable**, never unlimited/zero.
    Used/limit/remaining values are shown only when the dimension is serviceable with known limit;
    progress bar (ARIA progressbar) only when both usage and limit are known; exhausted is detected
    when used ≥ limit or remaining ≤ 0 and shown distinctly; clamped system-maximum note when
    `isClamped`; period/next-reset values only from Backend fields (no calculated resets).
    Byte dimensions use binary units; counts use invariant grouping.
  - `AccountFormat.Date` converts UTC to `Asia/Tehran` (fallback Iran Standard Time/local) and
    formats Jalali `yyyy/MM/dd HH:mm` when `LocalizationService.Language == fa`, Gregorian otherwise;
    null renders localized `Common.Unavailable`. Error, retry, loading and empty states localized.
- **Navigation/SEO/localization:** `NavMenu` includes Home/Chat/Documents/Account/Organization/
  Plan & Usage; `SeoCatalog` has noindex/nofollow private metadata for the new routes and
  `robots.txt` disallows them. All new strings are in both `.resx` files (653 keys each, parity).
- **Test environment:** provisioned via supported APIs (users via registration; organizations via
  creator accounts; members/roles via tenant member APIs; plans/subscriptions via platform admin
  APIs). Details/IDs/limits are in `FRONTEND_PROGRESS.md` Task 1.4 (credentials excluded from all
  documentation). No Backend/SQL/generated-client changes were made.

### 5.9 Chat experience and streaming architecture (Task 1.5)

- **Streaming pipeline (preserved):** `ChatStreamingClient` remains the only SSE implementation,
  posting the conversation array to `api/Chat/ChatStream` with optional `conversationId`, `title`,
  repeated `selectedDocumentIds` and numeric `operation` query parameters over the shared
  `CircuitHttpClient` handler chain (bearer, proactive refresh, 401 replay for buffered bodies,
  selective `X-Tenant-Id`). `SseEventReader` handles `data`/`event`/comments, JSON string chunks,
  `[DONE]`, and `event: error`; generated `ChatStreamAsync` is not used. `ChatService` maps stream/
  transport/API failures to `ChatServiceException` and `OperationCanceledException` for caller
  cancellation; `LocalizationService` supplies all messages; no message content is logged.
- **Send/completion flow:** `Chat.razor.SendAsync` takes a new turn version (`_turnVersion`),
  captures workspace selection version, builds request history from persisted screen messages plus
  the new user message, appends a user + streaming assistant message, streams chunks into the
  assistant message (throttled render, sticky auto-scroll), then checks versions before
  `CompleteTurnAsync`. Completion reloads conversation details (last message page) via
  `GetChatDetailsAsync`, refreshes the conversation list (`GetUserChatsAsync`), and resolves a new
  conversation id by polling recent conversations by title when `conversationId` was omitted.
  Backend persists turns only after full successful completion; cancelled/failed/empty turns are
  therefore marked `IsPersisted=false` on **both** user and assistant messages so they are excluded
  from subsequent `ChatRequestHistory` (no phantom history/duplicate context).
- **Cancellation/navigation:** `StopStreaming` cancels the current CTS (message shows stopped/not
  saved; input remains usable). `CancelActiveStream` increments `_turnVersion` and `_loadVersion`,
  cancels and nulls the CTS and clears `_isStreaming`; selecting a different conversation,
  `New chat`, and workspace change call it so the old stream is cancelled and its continuations
  are ignored at every await boundary (`turnVersion`/workspace checks in stream loop, completion,
  conversation resolution and finally). Stale turns cannot overwrite the new conversation,
  append messages, set errors, or affect streaming/scroll state. Sidebar actions remain available
  while streaming. Conversation/new-chat/workspace changes clear pending selected documents;
  document-catalog changes clear selections in the picker; only eligible (`IsRetrievable`) document
  snapshots are forwarded; stale responses are discarded.
- **Composer (`ChatComposer`):** has a local `_isSending` double-submit guard; clears input and
  requests focus **before** awaiting `OnSend` so drafts typed during streaming are not wiped on
  completion; textarea stays usable for drafting; Stop replaces Send while the stream is active;
  Enter/Shift+Enter IME-safe keyboard handling is preserved; failure leaves input usable and error
  text visible. Operation selector and document picker are disabled during streaming.
- **Document selection & RAG semantics:** picker loads tenant-scoped `DocumentsGETAsync` pages,
  filters to status 2/5, supports multi-select/search/load-more/visibility chips; selected IDs are
  sent as repeated `selectedDocumentIds` query values. Backend Q&A routes to the general RAG
  pipeline and ignores selected IDs for retrieval filtering; Summarization uses selected documents;
  Analysis/KeyPoints return 501 (mapped to unavailable message). UI/picker scope note and user
  guide state this explicitly; no document-scope restriction is claimed for Q&A.
- **Sources:** `GetChatDetailsAsync` returns per-message `ChatMessageSourceDto` (`documentId`,
  `chunkId`, `pageNumber`, `score`). `ChatSources` shows resolved document names from
  `GetDocumentAsync` lookups: unknown (`DocumentId` null) → `SourceUnknown`, not-yet-resolved →
  `SourceFallback` ("Document #id"), failed lookup → `SourceUnavailable` ("Source unavailable
  (document #id)"); page and score shown only when returned. `_documentNamesRevision` is passed
  through `ChatMessage`→`ChatSources` and compared in `ChatMessage.ShouldRender` (which also
  compares the sources collection reference) so async name resolution re-renders reliably. No
  citations/pages/links are fabricated; sources are populated after completion via details reload.
- **Display/localization:** markdown renderer unchanged (headings/lists/links/blockquotes/code
  with copy/table with `chat-table-wrap`); table styles added. Conversation sidebar dates use
  `AccountFormat.Date` (Jalali/Gregorian, Asia/Tehran); message times stay `HH:mm`. Sidebar toggle
  aria label reflects open/closed state. All new/updated strings are in both resx files (656 keys
  each). Workspace isolation continues via `ITenantContext` (Task 1.2) with turn/load version
  guards; no second streaming or tenant mechanism was introduced.
- **Backend gaps:** no conversation rename/delete or message mutation APIs; no streaming source
  event; Q&A not document-scoped; Analysis/KeyPoints unimplemented (501); history request body is
  limited to messages currently loaded in the UI page.

### 5.10 Plans, subscription, purchase and quota architecture (Task 1.8)

- **Service/API integration:** `ISubscriptionService`/`SubscriptionService` wraps the generated
  operations without modifying generated files: `PlansGETAsync` (`GET api/account/plans`,
  tenant-independent — no `X-Tenant-Id`), `SubscriptionGETAsync`
  (`GET api/account/workspaces/current/subscription`, tenant-scoped), `PurchasesPOSTAsync`
  (`POST api/account/purchases` with non-null `PlanCode` and optional idempotency key,
  tenant-scoped) and `PurchasesGETAsync` (`GET api/account/purchases/{id}`, tenant-scoped). Local
  validation rejects blank plan codes and over-long idempotency keys; envelope, API-exception,
  tenant-required, cancellation, timeout, transport and unexpected errors map to `AccountResult`
  with localized messages and optional `QuotaExceededDetail`. `SubscriptionNotifier` broadcasts
  successful activations/purchases so `/usage` reloads.
- **Plan catalog UX (`/plans`):** requires an active workspace (`WorkspaceStatePanel` otherwise),
  loads catalog + subscription concurrently with CTS and selection/load version guards. All plans
  from Backend are rendered (cards + comparison table) with name, description, type badge
  (Free/Demo/Paid), code, price/currency, billing period/months, validity duration, configured
  rules/legacy limits for all six dimensions, current-plan badge, default-selection badge, and
  Demo session notes. No price or quota is hardcoded. Provisional test/demo pricing and simulated
  payment notices are always visible. **Default selection:** first plan with
  `IsDefaultSelection=true`; otherwise Free if present, then a purchasable Paid plan, then first
  plan; selection is purely UI state and never sends a request until confirmation. Current plan
  matching compares `PlanCatalogItemModel.Code` with `CurrentSubscriptionModel.PlanCode`.
- **Activation/purchase workflow:** selecting a plan shows a summary; activation opens a
  confirmation dialog (focus moved to the dialog, Escape closes when not submitting). Free plans
  use the same `POST api/account/purchases` contract (no fake payment transaction). Paid plans
  require the Backend plan flags/pricing (`IsPurchasable`, price > 0, currency, billing period and
  months) only as UI gating; the confirmation explicitly labels the Mock Payment/simulated test
  transaction; Backend remains authoritative. Demo plans are displayed with available
  session/interval rules but are never purchasable from the frontend (Backend rejects Demo
  purchases). Non-owner members and Demo workspaces are blocked in UI with clear reasons.
  An in-flight flag disables repeated submit, a stable idempotency key is generated per
  confirmation, and the result is fetched again through `GET purchases/{id}` when possible.
  Purchase statuses `Pending=1`, `Succeeded=2`, `Failed=3`, `Cancelled=4`, `Expired=5` each render
  distinct result panels; success is shown only when the Backend response has `isSuccess=true`
  and status `Succeeded`; failed/cancelled/expired states show Backend failure fields and never
  claim activation. On success, catalog/subscription reload and `SubscriptionNotifier` fires.
- **Subscription dashboard (`/usage`):** loads limits, usage, subscription (tenant-scoped) and
  catalog (tenant-independent, best-effort for plan billing metadata) concurrently; if the
  subscription has `LatestPurchasePublicId`, `GET purchases/{id}` loads full latest-purchase
  details. Displays plan name/code/type, subscription state (Free/Active/Pending/Suspended/
  Cancelled/Expired/Demo/Unavailable), serviceability from Backend, starts/ends dates (or no
  expiration), billing period from matched catalog plan/latest purchase, source, latest purchase
  status/details, and action link to `/plans` labeled per state (view/upgrade/change/renew).
  Non-serviceable states show explanations and never assume paid features.
- **Quota dimensions and errors:** `/usage` renders all six dimensions from Backend
  (`MaxDocuments=1`, `MaxFileSizeBytes=2`, `MaxTotalStorageBytes=3`, `MaxMembers=4`,
  `MaxChatMessages=5`, `MaxDocumentUploads=6`), including multiple rules per dimension, used/limit/
  remaining, percentage badge, ARIA progress bar, period/start/end/next-reset, clamped maximum,
  zero/unavailable notes (non-positive or unserviceable = unavailable, never unlimited) and
  exhausted explanation with upgrade/renew link. `QuotaExceededParser` reads the additive
  `quota` object from envelopes and API exception bodies; `AccountResult`, `DocumentResult`,
  `ChatResult`, `ChatServiceException`, `ChatStreamingException`, `DocumentUploadApiResult`
  preserve it. Shared `Components/Account/QuotaExceededNotice` displays localized dimension,
  used/limit/remaining, period/reset, recommended action and a `/plans` action; integrated into
  document upload (200 envelope), organization add-member, chat stream (409 envelope) and
  usage/subscription load errors; generic messages are suppressed when quota details exist.
  Non-quota error handling is unchanged.
- **Workspace isolation:** `/plans` and `/usage` subscribe to `ITenantContext.ActiveWorkspaceChanged`;
  both cancel in-flight CTS, increment load/selection versions, clear previous workspace
  plans/subscription/latest purchase/limits/usage/errors/confirmation/result state and reload only
  for the new workspace; stale responses are discarded. `TenantRequestClassifier` adds
  `GET api/account/plans` as tenant-independent and `api/account/purchases*` as tenant-required;
  existing workspace-scoped header propagation is preserved.
- **Localization/theme/SEO:** all new strings are in neutral and Persian `.resx` files (840 keys
  each, parity verified); new CSS uses the shared `--ra-*` theme tokens, logical layout and
  responsive breakpoints for RTL/LTR and light/dark. `NavMenu` has a Plans link, Account card
  links to plans, `SeoCatalog` includes `/plans` noindex/nofollow and `robots.txt` disallows
  `/plans`.
- **Backend contract notes (no Backend changes):** live catalog currently exposes no Demo duration
  or expiry timestamp fields (only rule periods/intervals), so the UI shows the available Demo
  session rules and explicitly notes that no fixed expiry is returned. Live `ra-basic`/`ra-high`
  Paid plans have zero price/unset billing/purchasable=false, so the UI disables them and live Paid
  Mock Payment purchase remains pending until those plans are configured with pricing through
  supported platform APIs; no Demo plan is currently in the catalog.

---

## 6. Authentication flow

> **Verification status (Task 1.1 static; Task 1.2 live):** Task 1.1 verified all flows statically
> against the generated client and Backend `AuthController`, auth DTOs, `ClaimConstants` and
> `JwtTokenService`; Task 1.2 confirmed the Backend/Swagger is reachable and live-verified login
> (200 with tokens), logout revocation (200) and refresh-after-logout rejection (401). Browser-based
> ProtectedSessionStorage restore, in-app refresh rotation and UI error rendering were not
> browser-verified. Existing assessment doc `authentication-architecture-assessment.md` §3.5
> (login 204 / logout failure 200) is stale; the current controller returns 401 envelopes for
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
- **Tenant integration (implemented in Task 1.2):** the shared `AuthenticationHeaderHandler` now
  applies `X-Tenant-Id` selectively via `TenantRequestClassifier` for both normal and streaming
  clients; missing selection throws `TenantContextRequiredException` before send; 401 replay preserves
  the original request's tenant header; tenant-independent paths strip any tenant header. Compose
  authentication with tenant context as described in §5.5. `TenantContextService` subscribes to
  `TokensChanged` synchronously only for in-memory reset, respecting the no-reentrancy constraint.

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
- **Authenticated pages** (`/home`, `/chat`, `/documents`, `/account`, `/organization`, `/usage`,
  `/plans`, `/counter`, `/weather`) and system pages (`/not-found`, `/Error`): `noindex, nofollow`,
  no descriptions/canonical/OG, no user-specific metadata. Unknown paths fall back to `noindex,
  nofollow`.
- Metadata is Persian to match the current Persian page content (localization of page content is
  still incomplete); `og:locale` is `fa_IR`. Root `lang`/`dir` continue to be managed by Task 0.2.

### 9.3 robots.txt and sitemap

- `wwwroot/robots.txt`: allows `/`, disallows authenticated/system routes (`/home`, `/chat`,
  `/documents`, `/account`, `/organization`, `/usage`, `/plans`, `/counter`, `/weather`,
  `/not-found`, `/Error`), and intentionally leaves `/login` and `/register` crawlable so crawlers
  can read their `noindex` directives. It is not access control. The `Sitemap:` line is left as a
  commented placeholder because the absolute domain is not configured by default; add
  `Sitemap: https://<domain>/sitemap.xml` after configuring `Seo:PublicBaseUrl`.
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
| Private (auth required, or guest Demo for `/chat` and `/documents`) | `/home`, `/chat`, `/documents`, `/account`, `/organization`, `/usage`, `/plans` (public Demo section for anonymous), `/demo` (public guest status/recovery), `/counter`, `/weather` | `noindex, nofollow`; disallowed in robots.txt; not in sitemap |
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

---

## 11. Anonymous Demo Guest Architecture (Task 1.11)

### 11.1 Backend contract and generated client

Backend Task 1.10 added the anonymous Demo workflow. The live Swagger at
`https://localhost:7189/swagger/v1/swagger.json` was regenerated through the existing
`RagAssistant.Client` NSwag target (`dotnet msbuild RagAssistant.Client.csproj -t:GenerateApiClient`).
The generated client now contains:

- `GET api/demo/availability` → `AvailabilityAsync` / `DemoAvailabilityModel`
  (`CanStart`, `SessionLifetimeSeconds`, `DataRetentionSeconds`, `Message`).
- `POST api/demo/sessions` → `SessionsAsync` / `DemoSessionIssuedModel`
  (`Token`, `IssuedAtUtc`, `ExpiresAtUtc`; 201 success, 409 conflict, 429 rate limit).
- `GET api/demo/sessions/current` → `Current2Async` / `DemoSessionStatusModel`
  (`IsActive`, `Status`, `IssuedAtUtc`, `ExpiresAtUtc`, `ClosedAtUtc`, `LastActivityAtUtc`).

The same generated operations for documents, chat, and current-workspace limits/usage/subscription
now expose an optional `x_Demo_Token` parameter. Call sites in `DocumentService`, `ChatService`,
`PlanUsageService`, and `SubscriptionService` pass `cancellationToken:` explicitly so the
existing cancellation token is not bound to the generated demo-token parameter. Components never
pass the token directly; central header injection is used instead.

### 11.2 Demo session state and token storage

New `RagAssistant.Web.Demo` services are registered scoped per circuit in `Program.cs`:

- `DemoSessionPersistence` stores a `DemoPersistedSession` under the dedicated
  `ProtectedSessionStorage` key `RagAssistant.Web.DemoSession` (encrypted browser session storage,
  per-tab, no `localStorage`). No token is put in URLs, logs, error messages, or UI.
- `DemoSessionState` (`IDemoSessionState`) is the in-memory circuit state: token (accessible only
  through `GetTokenAsync` for the HTTP handler), issued/expires/last-activity/closed timestamps,
  numeric status, active/clock-expired flags, end reason, and revision/session version counters.
  It owns the `Changed`, `SessionChanged`, and `SessionEnded` events. Authentication token changes
  clear Demo state as `SignedIn`, and restore refuses to load a Demo token when JWT tokens exist.
- `DemoSessionService` (`IDemoSessionService`) implements availability, start, current status,
  and local end operations using the generated client, with guarded concurrent start/status calls,
  safe 400/401/403/404/409/429/5xx/network/timeout/cancellation mapping, and typed envelope message
  extraction for generated `ApiException<T>` responses. It returns `DemoResult<T>` and never
  returns the raw token to UI components.
- Expiration/revocation detection is Backend-authoritative: `IsActive=false` or HTTP 401 clears
  the local token and persisted copy, records `EndReason` (`Expired`, `Invalid`, `Ended`,
  `Exited`, or `SignedIn`), and raises state events. The UI displays remaining time from the
  Backend-issued `ExpiresAtUtc` but does not treat a client clock/countdown as authoritative.

### 11.3 Request and streaming header behavior

`TenantRequestClassifier` treats `api/demo/*` as tenant-independent. `DemoRequestClassifier`
defines the exact generated demo-enabled routes. `AuthenticationHeaderHandler`:

1. Restores the existing Bearer token path for non-auth requests.
2. Resolves `X-Demo-Token` only when no JWT access token exists and the request is an allowed
   demo-enabled route.
3. For Demo requests, removes `Authorization` and `X-Tenant-Id`, adds `X-Demo-Token`, and skips
   tenant requirement validation (the Backend resolves the Demo workspace from the token).
4. For non-Demo requests, always removes `X-Demo-Token`, then applies existing Bearer and tenant
   behavior unchanged.
5. On HTTP 401 for a Demo request, clears Demo state immediately (even for streaming responses)
   and returns the response without refresh/replay; the existing Bearer 401 refresh path is
   preserved only for non-Demo requests.

The custom `ChatStreamingClient` remains in use and shares `CircuitHttpClient.StreamingClient`
/ the same handler chain, so `api/Chat/ChatStream` receives `X-Demo-Token` and 401 ends the guest
session without replacing streaming with generated `ChatStreamAsync`.

### 11.4 Guest route, navigation and layout behavior

- `MainLayout` restores Demo state once per circuit, validates an existing Demo session through
  `GET api/demo/sessions/current` before rendering a guest route, throttles navigation-time
  revalidation (30 seconds), and subscribes to `DemoSessionState` events. It renders a guest
  header bar (Demo badge + remaining time, Login, Register, Exit Demo) when Demo is active, and
  Login/Register for anonymous non-Demo visitors.
- `NavMenu` is authorization-aware: authenticated users keep all existing links; active Demo
  guests see only Chat, Documents, and Demo status; anonymous non-Demo visitors see only public
  Plans/Demo entry links. Authenticated-only pages remain `[Authorize]`.
- Chat and Documents keep their existing implementations but are no longer `[Authorize]` at the
  route level; `MainLayout` renders them only for an active Demo guest or authenticated workspace
  user, otherwise redirects to login (`RedirectToLogin`). Both pages (and `ChatDocumentPicker`)
  treat `TenantContext.ActiveTenantPublicId` or `DemoSession.IsActive` as the workspace context,
  capture a combined `AccessVersion` (tenant selection + Demo session version), and clear/reload
  state on workspace/auth/Demo session changes. No duplicate Chat or Documents implementation was
  created.
- On Demo `SessionEnded` (Expired/Invalid/Ended), `MainLayout` redirects to `/demo?ended=1`, a
  public recovery page showing the ended message and Login/Register links. Explicit Exit Demo
  clears local state first and navigates to the same recovery state. No automatic new Demo
  session is created after expiry.
- `/plans` is publicly discoverable for anonymous visitors, shows a localized Demo trial section
  using the shared `DemoAccessCard` (availability, duration/retention from Backend, explicit
  Start, loading/duplicate guards, 409/errors, no payment/purchase UI for Demo), while the
  existing authenticated plan catalog/selection/purchase workflow and default selection rules are
  unchanged. The Landing page adds a Demo nav/hero CTA and a prerender-safe Demo section; its
  card loads availability in `OnAfterRenderAsync` only, so prerender never invokes JS interop.
- `/demo` is a new public recovery/status page (default shell) showing session status, expiry,
  refresh status, Exit Demo, recovery Login/Register links, and Backend-provided limits/usage via
  existing `PlanUsageService` (which now carries Demo headers through the handler). `/demo` is
  registered in `SeoCatalog` as `noindex, nofollow` and disallowed in `robots.txt`.

### 11.5 Localization and limitations

EN/FA resources cover Demo availability, activation/progress, active/expired status, invalid/
revoked session, guest nav/badge, exit, restrictions, login/register transitions, errors and
time formatting. Known limitations: Demo token restoration depends on per-tab
`ProtectedSessionStorage` (a new tab or disabled storage requires starting a session again;
JS-interop unavailability falls back to circuit-only memory); Backend 401 does not distinguish
expired vs revoked in the response body, so the UI chooses the localized expired/invalid message
using the last known server-issued expiry and always relies on Backend 401/`IsActive=false` as
authority; existing `/plans` generated subscription DTO deserialization can reject a null
`latestPurchaseStatus` on the Demo subscription response, so the `/demo` page displays Backend
limits/usage while `SubscriptionService` header integration remains available for callers.

---

## 12. UI/UX Audit Refinements (Task 1.12)

### 12.1 Generated client compatibility layer

`RagAssistant.Client/Serialization/Client.Serialization.cs` is a non-generated partial of the
NSwag `Client` implementing the generated `UpdateJsonSerializerSettings` partial hook. It adds a
`NullablePurchaseStatusConverter` so `latestPurchaseStatus: null` from
`GET api/account/workspaces/current/subscription` maps to the default enum instead of failing
deserialization. Consumers keep guarding UI with `latestPurchasePublicId` / plan presence, so no
invented purchase state is displayed. This resolves the Task 1.11 limitation and restores the
`/usage` subscription card and `/plans` subscription card for workspaces without a purchase
(including Demo); generated files remain untouched.

### 12.2 Responsive header behavior

`MainLayout.razor.css` mobile rules now give `.app-session` its own full-width wrapping row
(`flex: 1 1 100%`, `flex-wrap: wrap`, reset inline-start margin, child `min-width: 0`), let
`.preferences-controls` take remaining leading-row space, and constrain the Demo chip/time with
overflow/ellipsis. Guest and authenticated headers fit inside 390 px viewports without clipping;
desktop layout at 1440 px is unchanged. `NavMenu` order and existing breakpoints remain.

### 12.3 Bilingual static shell

Because `ReconnectModal` and `LandingLayout` are rendered outside the interactive circuit, they
cannot read the circuit-scoped `LocalizationService` language at prerender time.
`LocalizationService.GetForLanguage(key, language, args)` resolves a key for an explicit culture
without changing the active circuit culture. Static shells render `.localized-fa` and
`.localized-en` spans (with `lang` attributes); `wwwroot/app.css` hides the inactive language via
`html[lang="en"]` / `html[lang="fa"]` selectors set by the existing pre-paint script. Interactive
`EmptyLayout` subscribes to `Loc.Changed` and uses direct localized keys. `Error.razor` now uses
the existing `Error.DevWarning` + `Error.DevDetails` resources. `ReconnectModal.razor.css` was
corrected from malformed nested CSS to a valid `#components-reconnect-modal[open]` rule with
focus-visible button styling and responsive width.

### 12.4 Localized SEO metadata

`SeoPageMetadata` now carries optional `EnglishTitle`/`EnglishDescription` and resolves
`GetTitle(language)` / `GetDescription(language)`. `SeoCatalog` provides English metadata for
public and authenticated pages plus `GetOpenGraphLocale` (`en_US` / `fa_IR`). `SeoHeadUpdater`
injects `LocalizationService`, awaits initialization, subscribes to `Loc.Changed` and applies
language-aware title/description/OG locale; it is also mounted inside the interactive Landing
page so `/` head metadata updates after the client language preference is restored. Server
prerender still defaults to the catalog's Persian values because the browser preference is
localStorage-based; production SEO configuration (`Seo:PublicBaseUrl`, canonical/OG URL and
sitemap publication) remains an explicit deployment setting and no placeholder domain is used.

### 12.5 Verified Backend constraints relevant to Frontend

- **Chat SSE generation defect:** `POST /api/Chat/ChatStream?operation=1` (valid Bearer and
  tenant headers) returns HTTP 200 `text/event-stream` followed by
  `event: error` / `data: "An error occurred while generating the response."`. The frontend
  surfaces the SSE error and marks the turn not persisted, but successful streaming/cancellation/
  citations cannot be verified until the Backend generation provider is fixed.
- **Document permissions:** seeded platform owner/admin tokens carry `documents.create/read`
  (and chat permissions) without `documents.delete/update`; Backend DELETE returns 403.
  Frontend gating by JWT claims correctly hides those actions for those accounts; Demo guest
  permissions allow the verified Demo upload/delete flow.
- **Conversation-list latency:** direct Backend measurement was ~137 ms first call and ~45 ms
  subsequent calls; earlier multi-second/timeout observations were transient Backend cold state.
  Frontend has only a bounded 400 ms retry delay after the first turn to resolve the new
  conversation id (Backend does not return it on the stream request).
- **Q&A document scope:** remains unchanged from earlier tasks — `selectedDocumentIds` are used
  by document operations, while Q&A retrieval is workspace-wide; UI scope note remains accurate
  and no document-scoped retrieval is claimed.
