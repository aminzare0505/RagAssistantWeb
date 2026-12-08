# Authentication Architecture Assessment — RagAssistant.Web / RagAssistant.Client

> **Status:** Phase 0 deliverable (analysis only). No source file was created, modified, or deleted while producing this report.
> **Date:** 2026-12-07
> **Scope:** `RagAssistant.Web`, `RagAssistant.Client`. The Backend (`H:\AiProjects\RagAssistantApi`) is an external dependency and was only read to confirm the public API contract.

---

## 1. Current architecture

### 1.1 Solution layout

```
RagAssistant.Web.slnx                (slnx solution — 2 projects)
├─ RagAssistant.Web/                 Microsoft.NET.Sdk.Web, net10.0
│  ├─ Program.cs                     application entry point
│  ├─ Components/
│  │  ├─ App.razor                   HTML document host (App root component)
│  │  ├─ Routes.razor                Router + RouteView (no authorization)
│  │  ├─ _Imports.razor
│  │  ├─ Layout/                     MainLayout, NavMenu, ReconnectModal (+ scoped CSS/JS)
│  │  └─ Pages/                      Home, Counter, Weather, Error, NotFound
│  ├─ wwwroot/                       app.css, favicon, Bootstrap 5 (local copy)
│  ├─ appsettings.json               logging + (broken) Api section
│  ├─ appsettings.Development.json   logging only
│  └─ Properties/launchSettings.json https://localhost:7265 / http://localhost:5004
└─ RagAssistant.Client/              Microsoft.NET.Sdk, net10.0 (class library)
   ├─ nswag.json                     NSwag contract definition
   ├─ Generated/RagAssistantApiClient.cs   NSwag output (2,069 lines) — GENERATED, DO NOT EDIT
   ├─ Configuration/ApiClientOptions.cs    "Api" configuration model
   ├─ DependencyInjection.cs               AddRagAssistantApiClient(...)
   └─ Authentication/                      empty folder (no code yet)
```

### 1.2 Target frameworks and SDK

| Item | Value |
|---|---|
| `RagAssistant.Web` TFM | `net10.0` (Web SDK), `Nullable` + `ImplicitUsings` enabled, `BlazorDisableThrowNavigationException=true` |
| `RagAssistant.Client` TFM | `net10.0` (class library), `Nullable` + `ImplicitUsings` enabled |
| Installed SDK | 11.0.100 (builds the net10.0 projects successfully) |
| Client packages | `Microsoft.Extensions.Http` 11.0.0, `Microsoft.Extensions.Options.ConfigurationExtensions` 11.0.0, `NSwag.MSBuild` 14.8.0 (private) |
| Web packages | none (only `Microsoft.AspNetCore.App` shared framework + project reference to the Client) |

Baseline `dotnet build RagAssistant.Web.slnx` → **succeeded** (only NU1900 warnings from an unreachable corporate NuGet mirror).

### 1.3 Blazor hosting model and rendering modes

- Hosting model: **Blazor Web App (server host) with Interactive Server components**. `AddRazorComponents().AddInteractiveServerComponents()` and `MapRazorComponents<App>().AddInteractiveServerRenderMode()`.
- There is **no WebAssembly project** and no `AddInteractiveWebAssemblyComponents()`. Every API call is therefore executed on the Web server, never in the browser.
- Current per-page rendering (mixed):

| Component | Rendering today |
|---|---|
| `Home` (`/`) | Static SSR |
| `Counter` (`/counter`) | `@rendermode InteractiveServer` |
| `Weather` (`/weather`) | Static SSR + `[StreamRendering]` |
| `Error`, `NotFound` | Static SSR |
| Layout / NavMenu | Rendered by whatever page renders them |

### 1.4 Application entry point

`Program.cs`:
1. `AddRazorComponents().AddInteractiveServerComponents()`
2. `AddRagAssistantApiClient(builder.Configuration)` (Client library registration)
3. Exception handler + HSTS in non-Development, `UseStatusCodePagesWithReExecute("/not-found")`, `UseHttpsRedirection`, `UseAntiforgery`, `MapStaticAssets`, `MapRazorComponents<App>().AddInteractiveServerRenderMode()`.

There is no authentication, authorization, `AuthenticationStateProvider`, or HTTP message handler in the pipeline.

### 1.5 Existing dependency injection

| Service | Lifetime | Registration |
|---|---|---|
| `IClient` → `Client` (generated, typed `HttpClient`) | transient (typed client) | `Client/DependencyInjection.cs` |
| `ApiClientOptions` | not registered as `IOptions`; bound manually with `configuration.GetSection("Api").Get<ApiClientOptions>()` | same file |
| Blazor component services, circuit services, antiforgery | framework | `AddRazorComponents()` |

### 1.6 Configuration

`RagAssistant.Web/appsettings.json` is **currently invalid JSON**:

```json
{
  "Logging": { ... },
  "AllowedHosts": "*",
  { "Api": { "BaseUrl": "https://localhost:7189/", "TimeoutSeconds": 100 } }   // <-- nested object, no property name
}
```

`JsonConfigurationProvider` cannot parse this file, so configuration loading (and therefore `AddRagAssistantApiClient`, which throws when `Api:BaseUrl` is missing/invalid) fails at startup. This must be corrected (it is a defect, not a design choice). `appsettings.Development.json` contains logging only; the API base URL is **not** overridden per environment, although `Api:BaseUrl` is configuration-driven (`ApiClientOptions.SectionName = "Api"`), so environment-specific overrides are supported by the existing design.

### 1.7 UI libraries and CSS

- Bootstrap 5 (vendored under `wwwroot/lib/bootstrap/dist`, referenced in `App.razor` via `@Assets[...]`), `app.css` global theme, Razor **scoped CSS** (`*.razor.css`) per component, inline data-URI SVG icons in `NavMenu.razor.css`.
- No component library (no MudBlazor, Radzen, Fluent UI, Tailwind). No icon font.
- No dark/light theme switch, no CSS custom-property theme layer.

### 1.8 Routing and layout

- `Routes.razor`: `<Router AppAssembly="typeof(Program).Assembly" NotFoundPage="typeof(Pages.NotFound)">` with `RouteView` + `DefaultLayout="MainLayout"` and `FocusOnNavigate`.
- Layouts: `MainLayout` (sidebar + top row + content + `#blazor-error-ui`), no anonymous/empty layout.
- No `AuthorizeRouteView`, no `CascadingAuthenticationState`, no `[Authorize]` anywhere.

### 1.9 Localization and theme infrastructure

- **None.** All strings are hard-coded English literals in components; no `.resx`, no `IStringLocalizer`, no culture configuration, no RTL support (although the API returns Persian messages, e.g. `"عملیات با موفقیت انجام شد"`).
- **No theme infrastructure.** `app.css` hard-codes a blue link/button palette; Bootstrap is the de-facto design system.

### 1.10 Logging and exception handling

- `Microsoft.Extensions.Logging` with default configuration from `appsettings*.json` (`Default: Information`, `Microsoft.AspNetCore: Warning`).
- Unhandled server exceptions → `UseExceptionHandler("/Error")` in non-Development only; `Error.razor` displays a request id.
- Client-side unhandled circuit errors → `#blazor-error-ui` in `MainLayout` (static "reload" bar).
- No `ErrorBoundary`, no user-facing error mapping, no structured diagnostic logging around HTTP calls.

### 1.11 How the two projects communicate

```
Browser ──(SignalR / static HTTP)──> RagAssistant.Web (server)
                                          │
                                          │ IClient / Client (NSwag, typed HttpClient)
                                          ▼
                                 RagAssistant Backend  https://localhost:7189
```

`RagAssistant.Client` is a generated API wrapper only (no UI). `RagAssistant.Web` references it and resolves `IClient` from DI. Because the app is Interactive Server, the outbound API call originates on the Web server; the browser never receives a base URL for the API and never calls it directly.

---

## 2. Blazor hosting and rendering model

| Aspect | Assessment |
|---|---|
| Model | Blazor Web App, server-side hosting, **Interactive Server** only |
| Prerendering | Enabled by default per interactive page today (`Counter`); static SSR for the rest |
| Consequence for auth | Static SSR runs **without a SignalR circuit**, therefore without JS interop and without any browser-scoped state. Any token store based on browser storage (protected or not) is unusable during prerendering. |
| Recommended posture | Make the authenticated application shell **interactive from the root and disable prerendering** (`<Routes @rendermode="new InteractiveServerRenderMode(prerender: false)">`). Rationale in §7.2. |

---

## 3. Existing API authentication contract

### 3.1 Generated client (`RagAssistant.Client`)

| Item | Finding |
|---|---|
| Namespace | `RagAssistant.Client.Generated` |
| Interface | `public partial interface IClient` (18 operations) |
| Class | `public partial class Client : IClient` |
| Constructor | `public Client(System.Net.Http.HttpClient httpClient)` — HttpClient injected by `IHttpClientFactory`; `disposeHttpClient: false`; the client never disposes it |
| Base URL | Not part of the client (`useBaseUrl:false`), supplied by `HttpClient.BaseAddress` in `DependencyInjection.cs` |
| Serializer | `System.Text.Json` |
| CancellationToken | **Yes** — every operation has `CancellationToken cancellationToken = default` (also honoured by `ReadAsStringAsync`) |
| Error behavior | Only HTTP **200** is handled. Any other status (incl. 204/400/401/403/500) → `throw new ApiException(message, statusCode, responseBody, headers, null)`; the exception carries `StatusCode`, truncated `Response` body and headers |
| Envelope | Most operations return `{Type}ApiResponse` wrappers: `IsSuccess`, `Value`, `Message`, `Errors`, `StatusCode` |
| Generation | NSwag 14.8.0 via `nswag.json` (`runtime: Net100`, `fromDocument.url = https://localhost:7189/swagger/v1/swagger.json`, `operationGenerationMode: MultipleClientsFromOperationId`, `generateClientInterfaces: true`, `injectHttpClient: true`, `generateOptionalParameters: true`, output `Generated/RagAssistantApiClient.cs`) |
| Generation command | `dotnet msbuild RagAssistant.Client.csproj -t:GenerateApiClient` (target `GenerateApiClient`, defined in the csproj, **not** wired into the normal build) |
| Generated file | `RagAssistant.Client/Generated/RagAssistantApiClient.cs` — 2,069 lines, `[GeneratedCode("NSwag", ...)]`; **must never be edited by hand** (any regeneration overwrites it). Only `nswag.json` may be changed, and only if the API contract changes. |
| Non-generated files in Client | `DependencyInjection.cs`, `Configuration/ApiClientOptions.cs`, `nswag.json`, `RagAssistant.Client.csproj` |

### 3.2 Login

Method (`IClient`):

```csharp
Task<JwtTokenResultApiResponse> LoginAsync(
    LoginRequest? body = null,
    CancellationToken cancellationToken = default);
```

- HTTP: `POST api/auth/login`, `Content-Type: application/json`, accepts `application/json`.
- Request DTO `LoginRequest` — **username based, not email**:
  - `string? Username` →
  - `string? Password` →
- Response DTO `JwtTokenResultApiResponse`:
  - `bool IsSuccess`
  - `JwtTokenResult Value`
  - `string? Message`
  - `ICollection<string>? Errors`
  - `int StatusCode` (application-level status inside the envelope)

`JwtTokenResult`:

| Field | JSON | Type | Meaning |
|---|---|---|---|
| Access token | `accessToken` | `string?` | JWT bearer token |
| Refresh token | `refreshToken` | `string?` | opaque 64-byte base64 token |
| Access expiry | `accessTokenExpiresAtUtc` | `DateTimeOffset` | absolute UTC expiry |
| Refresh expiry | `refreshTokenExpiresAtUtc` | `DateTimeOffset` | absolute UTC expiry |
| Lifetime | `expiresInSeconds` | `int` | access-token lifetime in seconds |
| Token type | `tokenType` | `string?` | `"Bearer"` |
| Family id | `refreshTokenFamilyId` | `string?` | refresh-token family (rotation group) |

### 3.3 Refresh

```csharp
Task<JwtTokenResultApiResponse> RefreshAsync(RefreshTokenRequest? body = null, CancellationToken cancellationToken = default);
```

- `POST api/auth/refresh`; body `RefreshTokenRequest { string? RefreshToken }`; response is the same `JwtTokenResultApiResponse` (rotated access **and** refresh token).
- The backend rotates the refresh token (old token is replaced); the client must persist the **new** refresh token after every refresh.

### 3.4 Logout

```csharp
Task<JwtTokenResultApiResponse> LogoutAsync(RefreshTokenRequest? body = null, CancellationToken cancellationToken = default);
Task<JwtTokenResultApiResponse> LogoutAllAsync(CancellationToken cancellationToken = default);   // [Authorize] endpoint
Task<JwtTokenResultApiResponse> ChangePasswordAsync(ChangePasswordDto? body = null, CancellationToken cancellationToken = default);
```

- `POST api/auth/logout` revokes the supplied refresh token (`200` + envelope; failures are also returned as `200` with `IsSuccess = false`).
- `api/auth/logout-all` requires a valid bearer token; `api/auth/change-password` exists but is **out of scope** for this task.

### 3.5 HTTP status codes (contract level)

| Code | Meaning in this contract |
|---|---|
| 200 | Envelope returned. **Business failures are also 200** with `IsSuccess=false` (e.g. refresh/logout failure, `StatusCode:401` inside the body) |
| 204 | Login with invalid credentials: the action returns `null`, which ASP.NET Core converts to `204 No Content` → the generated client throws `ApiException(204)` |
| 400 | Model-binding/validation failures |
| 401 | Missing/expired bearer token on `[Authorize]` endpoints |
| 403 | Forbidden (no policy is exercised by the Web yet) |
| 500 | Unhandled server error |

> Verification note: the 200/204/401 semantics above were confirmed by reading the backend controller contract; they were **not** exercised against a running API in Phase 0 (the API was not running). The generated client alone only documents `200`.

### 3.6 User information and permissions

- **No "me"/profile/user-info operation exists** in the generated client (`Login, Refresh, Logout, LogoutAll, ChangePassword, GetUserChats, GetChatDetails, ChatStream, Documents{POST,GET,PUT,DELETE}, Test, Public, DocumentsGET3, DocumentsDELETE2, WriteDocuments`). No additional API call after login is required or available.
- Therefore the signed-in user's identity must be derived from the **access-token claims**. The API contract issues: `UserId`, `preferred_username`, `useremail`, `security_stamp`, role claims (emitted via `ClaimTypes.Role`, serialized to the JWT as `role` by the default outbound claim mapping) and `permission` claims (e.g. `documents.read`, `chat.create`).
- Permissions are **not** returned in the login response; they are only inside the JWT. The Web may surface them for UI decisions but must never treat them as an authorization boundary (the API is authoritative).

### 3.7 Explicitly unknown (not inferable)

1. Exact claim serialization shape when a user has a single role / single permission (JSON string vs. one-element array) — the parser must accept both.
2. Whether `403` is ever returned by endpoints used by the Web (defined, but not exercised).
3. Whether the backend returns a `WWW-Authenticate` header on `401` (the generated client ignores it).
4. Whether login failures produced by *exceptions* (not `null`) are mapped by a global exception filter — no filter was found in the read contract, but this is not guaranteed.

---

## 4. Existing reusable components

| Component | Reuse |
|---|---|
| `IClient` / `Client` + `AddRagAssistantApiClient` | **Yes** — the only API surface; keep registration, extend it, never duplicate it |
| `ApiClientOptions` (`Api:BaseUrl`, `Api:TimeoutSeconds`) | **Yes** — reuse for the refresh channel as well |
| Generated DTOs (`LoginRequest`, `JwtTokenResult`, `RefreshTokenRequest`, `*ApiResponse`, `ApiException`) | **Yes** — never re-declare them |
| `MainLayout`, `NavMenu`, scoped CSS conventions, Bootstrap 5 | **Yes** — extend for the authed user chrome |
| `Error.razor`, `NotFound.razor`, `#blazor-error-ui`, `ReconnectModal` | **Yes** — untouched |
| `app.css` palette / `.btn-primary`, `.form-control` styles | **Yes** — the login page uses them |
| Localization / theme infrastructure | **Does not exist** — nothing to reuse; see §5 |

---

## 5. Architecture gap analysis

| Area | Current State | Missing Components | Recommended Action |
|---|---|---|---|
| API Client | Generated NSwag `IClient/Client`, typed `HttpClient` with base URL/timeout; single registration | No auth channel abstraction, no message handler pipeline, no named client for token refresh | Keep registration; return `IHttpClientBuilder` from `AddRagAssistantApiClient`; add a named `HttpClient` for refresh; add `AuthenticationHeaderHandler` |
| Login UI | None (no `/login` page, no anonymous layout) | Login page, view model, validation, show/hide password, loading state, error surface, responsive layout | Create `Components/Pages/Login.razor` + `EmptyLayout` + scoped CSS using Bootstrap |
| Authentication Service | None | `IAuthenticationService` (`LoginAsync`, `LogoutAsync`, `GetCurrentUserAsync`, `RefreshTokenAsync`, status) | Create service in `RagAssistant.Web/Authentication` using the generated `IClient` |
| Token Storage | None | In-memory per-circuit store + persistence adapter | Scoped `ITokenStore` (server memory) + `ProtectedSessionStorage` adapter (encrypted, tab-scoped). **No** raw `localStorage` |
| Authentication State | None | `AuthenticationStateProvider` implementation, cascade, session restore | Custom `RagAuthenticationStateProvider` (scoped) + `AddCascadingAuthenticationState()` |
| HTTP Authorization | None | Bearer attachment, 401 handling | `DelegatingHandler` on the typed-client pipeline |
| Refresh Token | None | Single-flight refresh, rotation persistence, failure → sign-out | `ITokenStore.RefreshAsync` + `IRefreshTokenApi` (generated `Client` over a token-free named `HttpClient`) |
| Logout | None | Revoke + clear + navigate | `AuthenticationService.LogoutAsync` + button in layout/nav |
| Route Protection | None (`RouteView` only) | `AuthorizeRouteView`, `[Authorize]` on pages, redirect to login with return URL | Replace `RouteView` with `AuthorizeRouteView`; add `[Authorize]`; `RedirectToLogin` component |
| Error Handling | Global exception page + error bar only | Login error mapping (400/401/403/500/network/timeout), no token leakage | Map in `AuthenticationService`; user-friendly messages; log without secrets |
| Localization | None | — | Centralize new auth strings in one class; keep layout LTR + `dir="auto"` for server messages (documented as the localization seam) |
| Theme | Bootstrap + `app.css`, no theme layer | — | Reuse Bootstrap/app.css; no new framework |

---

## 6. Security considerations

1. **Token exposure to the browser.** Because the host is Interactive Server, tokens can stay in **server memory**; the browser never receives the access/refresh token. This is the strongest option available without Backend changes.
2. **Persistence trade-off.** A per-circuit in-memory store loses the session on a full page reload (F5/duplicate tab). Persisting to `ProtectedSessionStorage` keeps the session across reloads within the same tab; the payload is encrypted/authenticated with ASP.NET Data Protection keys, so the browser holds ciphertext, not usable JWTs. It is still replayable ciphertext — documented as a risk; `localStorage` is rejected (long-lived, cross-tab, higher exposure).
3. **No token in URL, no token in logs.** The access token is only ever placed in an `Authorization` header; the return URL carries no secrets. Logging must never include token values or the raw API response of a login.
4. **No password storage**, ever. The password lives in the component's edit model for the duration of the request and is nulled/cleared after submit.
5. **Open redirect.** `?returnUrl=` must be validated as a local path (`/`-prefixed, no `//`, no scheme/host) before navigation.
6. **Claim trust.** Claims are parsed from the JWT payload **without signature validation** — acceptable only for display/UI; the API re-validates the token on every call. No authorization decision in the Web may be considered a security boundary.
7. **Bearer over TLS.** The API base URL is HTTPS; `UseHttpsRedirection` is active.
8. **Antiforgery.** Blazor's interactive components are protected by the circuit; no new cookie-based endpoints are introduced, so no additional CSRF surface is added.
9. **Refresh-token rotation.** Every refresh rotates the token (Backend behavior); failing to persist the new refresh token would silently break the session — the store must update it atomically and treat refresh failure as sign-out.
10. **Concurrency.** Two parallel API calls must not trigger two refreshes (rotation would invalidate one of them) → single-flight refresh around the store.

---

## 7. Proposed implementation architecture

### 7.1 Design decisions

| Decision | Choice | Justification |
|---|---|---|
| Interactivity | Global Interactive Server with **prerender disabled** for the app shell | Tokens are resolved in the circuit; prerendering would render authorization decisions without JS interop and produce anonymous flashes / wrong redirects. SEO/prerender is irrelevant for an authenticated internal app. `Counter`'s local `@rendermode` is removed to avoid a nested rendermode conflict. |
| Token custody | **Server memory (scoped per circuit)**, mirrored to `ProtectedSessionStorage` | Tokens never reach the browser as cleartext; session survives F5 within the tab |
| Auth state | Custom `AuthenticationStateProvider` + `CascadingAuthenticationState` | Login/logout/refresh update state without full reloads |
| HTTP auth | `DelegatingHandler` added to the existing typed-client pipeline | No generated code touched, no duplicated `IClient` registration |
| Refresh | Single-flight refresh inside `ITokenStore`, using the generated `Client` over a **separate, handler-free** named `HttpClient` | Avoids the DI cycle `IClient → handler → token store → IClient` |
| Route protection | `AuthorizeRouteView` + `[Authorize]` on pages | Framework-supported, no custom routing hacks |
| User identity | JWT claim reader | No user-info endpoint exists; nothing is invented |

### 7.2 Files and responsibilities

```
RagAssistant.Web/
├─ Authentication/
│  ├─ TokenSet.cs                      immutable token bundle (+ expiry helpers)
│  ├─ ITokenStore.cs / SessionTokenStore.cs
│  │                                   scoped store: restore, set, clear, single-flight refresh,
│  │                                   proactive expiry, TokensChanged event
│  ├─ ITokenPersistence.cs / ProtectedSessionTokenPersistence.cs
│  │                                   crypto-isolated persistence adapter (ProtectedSessionStorage)
│  ├─ IRefreshTokenApi.cs / RefreshTokenApi.cs
│  │                                   POST api/auth/refresh via generated Client + named HttpClient
│  ├─ AccessTokenReader.cs             JWT payload → ClaimsPrincipal (no signature validation)
│  ├─ AuthenticationHeaderHandler.cs   attaches Bearer; 401 → one forced refresh → one retry
│  ├─ IAuthenticationService.cs / AuthenticationService.cs
│  │                                   login/logout/current user/refresh/status + error mapping
│  ├─ LoginResult.cs                   success/failure result of a login attempt
│  ├─ RagAuthenticationStateProvider.cs
│  │                                   AuthenticationState + restore gate + change notifications
│  ├─ AuthenticationExtensions.cs      AddRagAssistantAuthentication(IServiceCollection)
│  ├─ AuthenticationMessages.cs        centralized user-facing strings (localization seam)
│  └─ ReturnUrlValidator.cs            local-URL validation (open-redirect protection)
├─ Components/
│  ├─ Authentication/
│  │  ├─ AuthenticationStateRestorer.razor   triggers session restore after first render
│  │  └─ RedirectToLogin.razor               anonymous → /login?returnUrl=…
│  ├─ Layout/EmptyLayout.razor               anonymous shell (login page)
│  └─ Pages/Login.razor (+ .css)             login UI
└─ docs/authentication-architecture-assessment.md
```

Modified files: `Program.cs`, `Components/App.razor`, `Components/Routes.razor`, `Components/_Imports.razor`, `Components/Layout/MainLayout.razor`, `Components/Layout/NavMenu.razor`, `Components/Pages/Home.razor`, `Components/Pages/Counter.razor`, `Components/Pages/Weather.razor`, `wwwroot/app.css`, `appsettings.json`, plus `RagAssistant.Client/DependencyInjection.cs` (returns `IHttpClientBuilder` and registers the refresh `HttpClient`).

### 7.3 Dependency injection design

| Service | Lifetime | Notes |
|---|---|---|
| `IClient` → `Client` (typed) | transient | existing registration + `AddHttpMessageHandler<AuthenticationHeaderHandler>()` |
| `"RagAssistantApi.Refresh"` named `HttpClient` | factory-managed | same base address/timeout, **no** auth handler |
| `AuthenticationHeaderHandler` | transient | must not be singleton (captures scoped `ITokenStore`) |
| `ITokenPersistence` → `ProtectedSessionTokenPersistence` | scoped | circuit scope |
| `ITokenStore` → `SessionTokenStore` | scoped | circuit scope, one instance per tab/circuit |
| `IRefreshTokenApi` → `RefreshTokenApi` | scoped | uses `IHttpClientFactory` (singleton) + generated DTOs |
| `IAuthenticationService` → `AuthenticationService` | scoped | depends on `IClient`, `ITokenStore`, `IAccessTokenReader`, `ILogger` |
| `IAccessTokenReader` → `AccessTokenReader` | singleton | stateless |
| `RagAuthenticationStateProvider` | scoped | also exposed as `AuthenticationStateProvider` |
| Authorization | — | `AddAuthorization()`, `AddCascadingAuthenticationState()` |

### 7.4 Authentication flow

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser
    participant W as RagAssistant.Web (circuit)
    participant P as RagAuthenticationStateProvider
    participant S as SessionTokenStore
    participant H as AuthenticationHeaderHandler
    participant A as RagAssistant API

    B->>W: GET /weather (app shell, no prerender)
    W->>P: GetAuthenticationStateAsync()
    P-->>W: pending (Authorizing template)
    W->>P: InitializeAsync() from OnAfterRenderAsync
    P->>S: RestoreAsync()
    S->>B: ProtectedSessionStorage.GetAsync (encrypted)
    S-->>P: TokenSet or null
    P-->>W: state changed (anonymous → RedirectToLogin)
    W->>B: NavigateTo /login?returnUrl=%2Fweather
    B->>W: submit credentials
    W->>S: (via AuthenticationService) IClient.LoginAsync(LoginRequest)
    S->>H: SendAsync POST api/auth/login (no bearer)
    H->>A: POST api/auth/login
    A-->>H: 200 JwtTokenResultApiResponse
    H-->>S: envelope
    S->>S: persist TokenSet (memory + ProtectedSessionStorage)
    S-->>P: TokensChanged
    P-->>W: state changed (authenticated)
    W->>B: NavigateTo returnUrl
    Note over H,A: every later API call
    W->>H: request
    H->>S: GetValidAccessTokenAsync()
    alt access token expiring
        S->>A: POST api/auth/refresh (named client, no handler)
        A-->>S: rotated tokens
        S->>S: persist + TokensChanged
    end
    H->>A: request + Authorization: Bearer <access>
    alt 401
        H->>S: forced refresh (single-flight)
        S-->>H: new token or null
        H->>A: retry once (cloned request)
        Note over S,P: refresh failure ⇒ clear tokens ⇒ anonymous ⇒ protected route redirects to /login
    end
```

### 7.5 HTTP request pipeline

```
API call
  → AuthenticationHeaderHandler (bearer attach, proactive refresh, 401 retry)
  → HttpClientHandler
  → RagAssistant API
```

Only the typed `IClient` pipeline contains the handler. The refresh channel (`IRefreshTokenApi`) uses the named `"RagAssistantApi.Refresh"` client, which has **no** handler, guaranteeing no recursion and no circular DI.

### 7.6 Token lifecycle

| Event | Behavior |
|---|---|
| Login success | Persist access + refresh + expiries; raise `TokensChanged`; state becomes authenticated |
| API call | Attach access token; if it expires within 60 s, refresh first |
| 401 from API | Force one single-flight refresh, retry request once; a second 401 is returned to the caller |
| Refresh success | Replace **both** tokens (rotation), persist, raise `TokensChanged` (claims may change) |
| Refresh failure | Clear tokens, unauthenticated state → protected pages redirect to `/login` |
| Logout | Best-effort `POST api/auth/logout` with the refresh token, then always clear local tokens and storage |
| Circuit end / tab close | `ProtectedSessionStorage` entry disappears with the tab; memory is released with the circuit |
| Session restore | On circuit start, load persisted tokens; ignore/clear them when the refresh token already expired |

### 7.7 Login / logout navigation

- Anonymous → protected page: `RedirectToLogin` → `/login?returnUrl=<encoded current path+query>` (`replace: true`).
- Successful login: validate `returnUrl` (local only) → `NavigateTo(returnUrl, replace: true)` → `/` fallback.
- Already authenticated visiting `/login`: redirect to home (no full reload).
- Logout: `AuthenticationService.LogoutAsync()` → clear state → `NavigateTo("/login", replace: true)`.
- No full-page reloads anywhere (interactive circuit stays alive).

---

## 8. Expected files to create or modify

**Create (Web):** `Authentication/*` (13 files), `Components/Authentication/AuthenticationStateRestorer.razor`, `Components/Authentication/RedirectToLogin.razor`, `Components/Layout/EmptyLayout.razor`, `Components/Pages/Login.razor`, `Components/Pages/Login.razor.css`, `docs/authentication-architecture-assessment.md`.

**Create (tests):** `RagAssistant.Web.Tests/` (xunit) with focused tests for token store, JWT claim reader, login error mapping, header handler, return-URL validation.

**Modify (Web):** `Program.cs`, `Components/App.razor`, `Components/Routes.razor`, `Components/_Imports.razor`, `Components/Layout/MainLayout.razor`, `Components/Layout/NavMenu.razor`, `Components/Pages/Home.razor`, `Components/Pages/Counter.razor`, `Components/Pages/Weather.razor`, `wwwroot/app.css`, `appsettings.json`, `RagAssistant.Web.slnx` (add test project).

**Modify (Client):** `DependencyInjection.cs` only (return `IHttpClientBuilder`, add the refresh named client). `Generated/RagAssistantApiClient.cs` and `nswag.json` are untouched.

**Never touch:** Backend projects, controllers, services, DTOs, database, OpenAPI, generated client output.

---

## 9. Risks and unresolved questions

| # | Risk / question | Mitigation / status |
|---|---|---|
| 1 | `appsettings.json` is invalid JSON → app cannot start | Fix as part of implementation (defect, not redesign) |
| 2 | Access claims can only be read from the JWT (no user endpoint) | Parse payload generically (string *and* array forms); no signature validation, display only |
| 3 | Prerender disabled → no server-rendered HTML | Accepted trade-off; documented; required for JS-interop-based session restore |
| 4 | `ProtectedSessionStorage` requires Data Protection keys; key-ring reset invalidates persisted sessions | Acceptable: users simply sign in again; protected payload includes expiry |
| 5 | Refresh-token rotation + concurrent calls | Single-flight refresh with a semaphore + double-check; covered by tests |
| 6 | 401-retry requires request re-send; non-buffered request bodies cannot be replayed | Only retry when the body can be buffered; otherwise surface the 401 |
| 7 | The API is not running in this environment | Login cannot be verified end-to-end against the live API unless the Backend is started; documented as a limitation |
| 8 | Login failure may be `204` (contract) or `200` + `IsSuccess=false` (envelope convention) | Handle **both** plus `401`; all mapping covered by unit tests |
| 9 | No localization/theme infrastructure to integrate with | New strings centralized in `AuthenticationMessages`; Bootstrap/app.css reused; no new framework |
| 10 | Sessions are per-tab (ProtectedSessionStorage) | Documented; per-tab is intentional for token custody |
| 11 | Global `@rendermode` conflicts with `Counter`'s local directive | Remove the local directive (and `[StreamRendering]` from Weather) when converting to global interactivity |
| 12 | `NU1900` warnings from an unreachable NuGet mirror | Cosmetic; build succeeds |

---

## 10. Phase 1 verification plan

1. `dotnet build RagAssistant.Web.slnx` — 0 errors.
2. `dotnet test` — focused unit tests (token store, refresh single-flight, claim parsing, login error mapping, handler bearer/retry, return-URL validation).
3. Start the Web app; confirm `/login` renders and `/` redirects to `/login` (interactive circuit).
4. If the Backend can be started locally (SQL Server + user secrets are present), verify: successful login, invalid credentials, protected route access, logout, refresh.
5. Post-implementation review: no generated file touched, no Backend file touched, DI lifetimes consistent, no DI cycles, report updated.

---

## 11. As-built amendments (Phase 2)

This section records where the implementation differs from the proposal above and why. Sections 7-10
are left as written during Phase 0 for traceability; where they conflict with this section, this
section is authoritative.

### 11.1 Divergences from the proposal

| # | Proposal (section 7) | Implemented | Reason |
|---|---|---|---|
| 1 | `IClient` registered by `IHttpClientFactory` as a typed client with `AddHttpMessageHandler<AuthenticationHeaderHandler>()` | A circuit-scoped `CircuitHttpClient` owns its own `HttpClient` (`SocketsHttpHandler`, pooled connection lifetime 5 min) and `IClient` is resolved from it (`services.TryAddScoped<IClient>(p => new Client(p.GetRequiredService<CircuitHttpClient>().Client))`) | `IHttpClientFactory` pools handler instances process-wide. A handler that depends on the scoped, per-circuit `ITokenStore` would leak one user's credentials into another user's circuit. The handler chain therefore must live exactly as long as the circuit. |
| 2 | `RagAssistant.Client.AddRagAssistantApiClient` returns `IHttpClientBuilder` and registers the typed client | It returns `IServiceCollection`, binds/validates `ApiClientOptions` and registers only the token-free named client (`ApiClientNames.Refresh`) | The authenticated `IClient` must be registered by the host so the handler can see circuit-scoped state; this also keeps a single registration point and avoids duplicates. |
| 3 | `Components/Authentication/AuthenticationStateRestorer.razor` triggers the restore after first render | Not created. `RagAuthenticationStateProvider.GetAuthenticationStateAsync` awaits `ITokenStore.GetAsync` (which restores once, `RestoreAsync` is idempotent) | `AuthorizeRouteView` renders its `Authorizing` template until the state resolves, so a separate restorer component adds no value. Persistence failures degrade to anonymous instead of blocking. |
| 4 | Http pipeline only protects the circuit | `MapRazorComponents<App>().AddInteractiveServerRenderMode().AllowAnonymous()` in `Program.cs` | The `[Authorize]` attribute on pages is also copyied into endpoint metadata, so the HTTP request to `/` was challenged by the authorization middleware. This app has no cookie/token authentication scheme reachable from a plain HTTP request, and the challenge threw `Unable to find the required 'IAuthenticationService' service` (HTTP 500 on `/`, `/counter`, `/weather`). With prerendering disabled the HTTP response contains only the app shell, therefore endpoint-level authorization is meaningless here; it is enforced inside the circuit by `AuthorizeRouteView`. |
| 5 | Refresh handled inside the handler only on expiry | Proactive refresh before sending (`GetValidAccessTokenAsync`, 60 s skew) plus a forced refresh and a single replayed request after a 401 | Avoids sending requests that are about to fail and recovers from a token revoked server-side. |
| 6 | (not listed) | `AuthenticationUser`, `AuthenticationClaimTypes`, `LoginResult`, `ReturnUrlValidator` | Small read-only helpers needed by the UI/state layer and by open-redirect protection; no extra packages. |

### 11.2 Actual file inventory

Created in `RagAssistant.Web/Authentication/` (19 files):
`AccessTokenReader.cs`, `AuthenticationClaimTypes.cs`, `AuthenticationExtensions.cs`,
`AuthenticationHeaderHandler.cs`, `AuthenticationMessages.cs`, `AuthenticationService.cs`,
`AuthenticationUser.cs`, `CircuitHttpClient.cs`, `IAccessTokenReader.cs`,
`IAuthenticationService.cs`, `IRefreshTokenApi.cs`, `ITokenPersistence.cs`, `ITokenStore.cs`,
`LoginResult.cs`, `ProtectedSessionTokenPersistence.cs`, `RagAuthenticationStateProvider.cs`,
`RefreshTokenApi.cs`, `ReturnUrlValidator.cs`, `SessionTokenStore.cs`, `TokenSet.cs`.

Created in `RagAssistant.Web/Components/`: `Authentication/RedirectToLogin.razor`,
`Layout/EmptyLayout.razor`, `Pages/Login.razor`, `Pages/Login.razor.css`.

Created docs: `docs/authentication-architecture-assessment.md` (this file).

Modified:
`Program.cs`, `Components/App.razor`, `Components/Routes.razor`, `Components/_Imports.razor`,
`Components/Layout/MainLayout.razor`, `Components/Layout/MainLayout.razor.css`,
`Components/Pages/Home.razor`, `Components/Pages/Counter.razor`, `Components/Pages/Weather.razor`,
`wwwroot/app.css`, `appsettings.json`, `RagAssistant.Client/DependencyInjection.cs`,
`RagAssistant.Web.slnx` (test project added).

Unchanged on purpose: `RagAssistant.Client/Generated/RagAssistantApiClient.cs` (2019 output),
`RagAssistant.Client/nswag.json`, `Components/Layout/NavMenu.razor`, all Backend files.

Created test project `RagAssistant.Web.Tests/` (net10.0, xunit 2.9.2, xunit.runner.visualstudio 2.8.2,
Microsoft.NET.Test.Sdk 17.12.0): 8 test files, 66 tests.

### 11.3 Final DI graph (as built)

```
IClient (scoped) -> Generated Client -> CircuitHttpClient.HttpClient (one per circuit)
                                        -> AuthenticationHeaderHandler (scoped)
                                           -> ITokenStore / SessionTokenStore (scoped)
                                              -> ITokenPersistence (scoped)
                                              -> IRefreshTokenApi (scoped)
                                                 -> IHttpClientFactory named "RagAssistantApi.Refresh"
                                                    -> Generated Client (no auth handler)
AuthenticationStateProvider -> RagAuthenticationStateProvider (scoped) -> ITokenStore + IAccessTokenReader
IAuthenticationService (scoped) -> IClient + ITokenStore + IAccessTokenReader + TimeProvider
```

No cycle exists: the refresh channel never resolves `IClient` or the handler.

### 11.4 Verification results (actual)

| Check | Result |
|---|---|
| `dotnet build RagAssistant.Web.slnx` | Build succeeded, 0 errors, 4 NU1900 warnings (unreachable third-party NuGet mirror) |
| `dotnet test RagAssistant.Web.slnx` | 66 passed, 0 failed, 0 skipped |
| Web app starts | `Now listening on: https://localhost:7265`, no startup validation errors |
| `GET /login`, `/`, `/counter`, `/weather`, `/not-found` | HTTP 200 (app shell; prerendering is disabled by design) |
| Login page markup | Verified by a component render test (`HtmlRenderer`): username field, password field (`type=password`), show/hide toggle, submit button, no pre-submit error alert and no spinner |
| Login against the real API | **Not verified** - the API at `https://localhost:7189` refused the connection during this session |
| Protected route redirect / login / logout / token attachment / refresh in a browser | Not verified end-to-end (requires the Backend and a browser); logic is covered by unit tests instead |

### 11.5 Remaining limitations

1. No live end-to-end verification: the Backend was not running. `Api:BaseUrl` must point at a reachable
   API and the API's `Jwt:SecretKey` user secret must be set for login to succeed.
2. AuthorizeRouteView protects the circuit; the HTTP endpoints are `AllowAnonymous`. If a **static SSR**
   page requiring authorization is added later, it must not rely on `[Authorize]` alone.
3. Replaying a request after a 401 requires a buffered body. Streaming uploads
   (`DocumentsPOSTAsync`, multipart) are surfaced as 401 instead of being retried.
4. Refresh-token rotation means a replayed persisted ciphertext (two tabs sharing `ProtectedSessionStorage`)
   fails on the second refresh; the loser is signed out. Documented, not solved.
5. Sessions are per-tab (`ProtectedSessionStorage`). A new tab requires a new sign-in.
6. No `/me` endpoint: identity, roles and permissions come exclusively from the JWT payload, which is
   parsed without signature validation and is not a security boundary (the API authorizes every call).
7. No localization infrastructure exists; strings are centralized in `AuthenticationMessages`.
8. `NavMenu.razor` still shows the template links (Home / Counter / Weather); no auth-aware menu entries
   were added because no authenticated feature pages exist yet.
9. NU1900 warnings remain: `nuget.devneeds.ir` is listed as a package source in the machine-level
   NuGet configuration but is unreachable.
