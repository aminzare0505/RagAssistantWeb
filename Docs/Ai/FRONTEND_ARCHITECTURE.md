# RagAssistant Frontend — Architecture

> **Status:** As-built baseline, captured 2026-12-14 (Task 0.1).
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
   │  ├─ Components/
   │  │  ├─ App.razor                       HTML document host (root component)
   │  │  ├─ Routes.razor                    Router + AuthorizeRouteView
   │  │  ├─ _Imports.razor
   │  │  ├─ Authentication/                 AuthBrand, RedirectToLogin
   │  │  ├─ Layout/                         MainLayout, EmptyLayout, LandingLayout, NavMenu, ReconnectModal
   │  │  └─ Pages/                          Landing, Home, Login, Register, Documents, Chat/*, Counter, Weather, Error, NotFound
   │  ├─ docs/                              architecture assessment documents (see §10)
   │  └─ wwwroot/                           app.css, css/auth.css, js/chat.js, landing/*, lib/bootstrap, favicon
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
- **Prerendering is disabled** (`new InteractiveServerRenderMode(prerender: false)` in `App.razor`).
  Rationale: authentication state is restored from `ProtectedSessionStorage` (JS interop) inside the
  circuit; prerendering would briefly render protected pages as anonymous.
- **Consequence:** the HTTP response contains only the application shell. All API calls execute on
  the Web server inside the circuit; the browser never receives the API base URL or a token.
- **Endpoint authorization:** component endpoints are `AllowAnonymous()` at the HTTP level.
  Authorization is enforced **inside the circuit** by `AuthorizeRouteView` (see §6).
- No WebAssembly project exists. No `AddInteractiveWebAssemblyComponents()`.

Middleware pipeline (`Program.cs`):

1. `AddRazorComponents().AddInteractiveServerComponents()`
2. `AddRagAssistantApiClient(builder.Configuration)` — binds/validates `Api:*`, registers refresh channel
3. `AddRagAssistantAuthentication()` — token custody, auth service, handler, state provider
4. `AddScoped<IDocumentService, DocumentService>()`
5. `AddScoped<IChatService, ChatService>()`
6. `UseExceptionHandler("/Error")` + `UseHsts()` (non-Development only)
7. `UseStatusCodePagesWithReExecute("/not-found")`
8. `UseHttpsRedirection()`, `UseAntiforgery()`, `MapStaticAssets()`
9. `MapRazorComponents<App>().AddInteractiveServerRenderMode().AllowAnonymous()`

---

## 3. Pages and routes

| Route | Component | Layout | Access | Notes |
|---|---|---|---|---|
| `/` | `Pages/Landing.razor` | `LandingLayout` | Public | Marketing/landing page; Persian RTL; has `<PageTitle>` + meta description; loads landing CSS/JS |
| `/login` | `Pages/Login.razor` | `EmptyLayout` | Public | Sign-in; `noindex`; `returnUrl` support |
| `/register` | `Pages/Register.razor` | `EmptyLayout` | Public | Registration; `noindex`; redirects to login with `registered=1` |
| `/home` | `Pages/Home.razor` | `MainLayout` | `[Authorize]` | Signed-in landing; shows roles/permissions |
| `/documents` | `Pages/Documents.razor` | `MainLayout` | `[Authorize]` | Document management (list/upload/edit/delete/dialogs) |
| `/chat` | `Pages/Chat/Chat.razor` | `MainLayout` | `[Authorize]` | RAG chat with SSE streaming |
| `/counter` | `Pages/Counter.razor` | `MainLayout` | `[Authorize]` | Template page (legacy) |
| `/weather` | `Pages/Weather.razor` | `MainLayout` | `[Authorize]` | Template page (legacy) |
| `/not-found` | `Pages/NotFound.razor` | `MainLayout` | Public | Status-code re-execute target |
| `/Error` | `Pages/Error.razor` | default | Public | Exception handler target |

Unknown routes render `Pages/NotFound` (set as `NotFoundPage` on the `Router`).

---

## 4. Layouts and shared components

- **`MainLayout`** — authenticated shell: header with brand, `NavMenu`, user chip + sign-out (via
  `AuthorizeView`), `<main>` content, `#blazor-error-ui`. Sets `dir="rtl" lang="fa"` on its shell.
- **`EmptyLayout`** — anonymous shell used by Login/Register (no navigation chrome).
- **`LandingLayout`** — wraps the landing page; `dir="rtl" lang="fa"`; own `#blazor-error-ui`.
- **`NavMenu`** — primary navigation: Home, Chat, Documents (inline SVG icons, Persian labels).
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
- Operations used by the app include auth (login/refresh/logout), documents
  (list/details/upload/update/delete), and chat (list/details/stream). Chat streaming uses a custom
  SSE client because the generated `ChatStreamAsync` discards the response body.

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

---

## 6. Authentication flow

- **Token custody:** server memory per circuit (`SessionTokenStore`), mirrored to
  `ProtectedSessionStorage` (encrypted, tab-scoped). Tokens never reach the browser as cleartext.
- **State:** `RagAuthenticationStateProvider` (scoped) implements `AuthenticationStateProvider`;
  `CascadingAuthenticationState` + `AuthorizeRouteView` drive routing decisions.
- **HTTP authorization:** `AuthenticationHeaderHandler` attaches the bearer token, performs
  proactive refresh (60 s skew), and performs at most one replay after a 401 when the request body
  can be buffered.
- **Refresh:** single-flight refresh inside the token store using a separate, handler-free named
  `HttpClient` (`ApiClientNames.Refresh`), avoiding a DI cycle. Refresh-token rotation is persisted.
- **Identity:** derived from JWT claims (`AccessTokenReader`), parsed without signature validation
  (display/UI only; the API re-validates). Permissions come from `permission` claims.
- **Route protection:** `[Authorize]` on protected pages; `AuthorizeRouteView` shows `Authorizing`
  until state resolves, then `RedirectToLogin` for anonymous users.
- **Logout:** best-effort revoke, then clear local tokens/storage, then navigate to `/login`.

---

## 7. Localization and RTL/LTR

- **No localization infrastructure** exists (no `.resx`, no `IStringLocalizer`). User-facing strings
  are literals centralized per area (`AuthenticationMessages`, `DocumentMessages`, `ChatMessages`,
  `DocumentUiText`).
- **RTL/LTR:** authenticated shell and landing use `dir="rtl"`; auth pages use `dir="rtl"`; dynamic
  message content uses `dir="auto"` where appropriate. The root `<html>` in `App.razor` declares
  `lang="en"` — page-level `lang="fa"` is applied on RTL containers. This is a known inconsistency
  to review before SEO work.
- Persian and English content coexist; the API returns its own localized messages.

---

## 8. Theme implementation

- **Baseline:** Bootstrap 5 CSS (vendored under `wwwroot/lib/bootstrap/dist`, CSS only — no
  Bootstrap JS), global `wwwroot/app.css` palette, page/component Razor scoped CSS, and a separate
  landing theme under `wwwroot/landing/`.
- **No dark/light theme switcher and no CSS custom-property theme layer exist yet.** Blue/light-blue/
  white is the de-facto palette. Adding themes must follow `FRONTEND_RULES.md` §2.

---

## 9. SEO and rendering strategy

- **Rendering:** Interactive Server, prerendering disabled → initial HTML is the app shell only.
  `<PageTitle>` / `<HeadContent>` are applied by the circuit, not in the static response. This limits
  what search engines can see without an approved rendering change.
- **Public pages:** `/`, `/login`, `/register` (auth pages marked `noindex`).
- **Private pages:** `/home`, `/chat`, `/documents`, `/counter`, `/weather` and all authenticated
  content must not be indexed.
- **Baseline SEO assets:** landing has a title and meta description; `favicon.png` exists. **No
  `robots.txt` and no sitemap exist.** No canonical/Open Graph/JSON-LD is present.
- Any SEO change must first evaluate the rendering constraint (§2) and be approved; see
  `FRONTEND_RULES.md` §5.

### 9.1 Public / private boundary summary

| Category | Routes |
|---|---|
| Public, indexable candidates | `/` |
| Public, currently `noindex` | `/login`, `/register` |
| Private (auth required) | `/home`, `/chat`, `/documents`, `/counter`, `/weather` |
| System | `/not-found`, `/Error` |

---

## 10. Existing documentation (preserved)

The following assessment documents exist under `RagAssistant.Web/docs/` and are preserved as
historical/technical references:

- `authentication-architecture-assessment.md`
- `documents-page-assessment.md`
- `chat-architecture-assessment.md`

These describe earlier phases (including a test project that has since been deleted). They are
**not** the active rules/progress documents; the active ones live under `Docs/Ai/` and `Docs/`.
