# RagAssistant Frontend — Development Rules

> **Status:** Active. Applies to every future Frontend task.
> **Created:** 2026-12-14 (Task 0.1)
> **Scope:** The Frontend solution under `RagAssistant.Web/RagAssistant.Web/`
> (`RagAssistant.Web`, `RagAssistant.Client`). Backend and database are out of scope unless
> explicitly approved.

This document is the single source of truth for how Frontend work must be done. If a task
contradicts these rules, stop and ask before proceeding. These rules are mandatory, not advisory.

---

## 0. Mandatory workflow for every task

1. Read `Docs/Ai/FRONTEND_PROGRESS.md` first to understand where development stands.
2. Read this file and `Docs/Ai/FRONTEND_ARCHITECTURE.md` before changing architecture.
3. Implement only what the current task requests (see §6 Scope Control).
4. Update the documentation required by §8 **before** declaring the task complete.
5. Report honestly whether a build was run and its real result. Never claim testing that did not
   happen (see §7 No-Testing Policy).

---

## 1. Architecture and Project Boundaries

- Respect the existing Blazor architecture and project structure. Do not restructure the solution
  without an approved task.
- Keep responsibilities separated:
  - **UI components** (`Components/Pages`, `Components/Layout`, `Components/Authentication`) render
    and orchestrate only.
  - **Services** (`Documents/`, `Chat/`, `Authentication/`) contain use cases and API orchestration.
  - **Models / DTOs** come from the generated client; do not re-declare API DTOs.
  - **API communication** goes through the generated `IClient` and the circuit-scoped
    `CircuitHttpClient`, never through ad-hoc `HttpClient` usage in components.
- Use the existing `RagAssistant.Client` library for API communication. It is the only API surface.
- **Never manually modify NSwag-generated files.** `RagAssistant.Client/Generated/RagAssistantApiClient.cs`
  is generated output; any manual edit is overwritten on regeneration. Only `nswag.json` may be
  changed, and only when the backend contract changes.
- Do not introduce unnecessary dependencies or architectural complexity. Prefer the existing stack
  (Blazor, Bootstrap CSS, Razor scoped CSS, the generated client).
- Do not modify Backend code unless explicitly approved.
- Reuse existing components, services, models, and helpers where appropriate. Do not duplicate
  token, HTTP, notification, or formatting infrastructure.

---

## 2. UI/UX and Design Standards

- Follow the existing RagAssistant visual identity.
- Primary design direction: **blue, light blue, and white**. Preserve the established palette in
  `wwwroot/app.css`, `wwwroot/css/auth.css`, and the landing theme.
- Keep the interface simple, modern, professional, and responsive. Avoid unnecessary
  dashboard-style complexity.
- Support **Persian and English**, including correct RTL/LTR behavior. The document root
  (`lang`/`dir`) is managed by the localization infrastructure; mixed content uses `dir="auto"`
  where appropriate. Do not hard-code `dir`/`lang` on page wrappers. Do not break RTL layout.
- All user-facing UI text must live in `Resources/SharedResources*.resx` and be resolved through
  `LocalizationService` (`Loc["Key"]`), including validation messages, service error messages and
  accessibility labels. Use `LocalizedValidationMessage` for DataAnnotations token keys
  (`Validation.*`). Directional icons and layouts must be mirrored with direction-aware CSS or
  `Loc.IsRightToLeft`; the landing LTR overrides live in `wwwroot/landing/css/landing-ltr.css`.
- Support **light and dark themes**. Use the shared CSS custom-property layer in
  `wwwroot/css/theme.css`, the `ThemeService`, and the single `PreferencesControls` toggle; do not
  fork component styles per theme or hard-code new color literals (Task 0.2).
- Maintain consistent typography, spacing, buttons, forms, and navigation across pages.
- Preserve existing completed pages and components unless the task explicitly requires changes.
- Accessibility is part of design: labels, focus visibility, keyboard navigation, and sufficient
  color contrast are required, not optional.

---

## 3. Blazor Development Standards

- Follow recommended Blazor component lifecycle and rendering practices (`OnInitialized*`,
  `OnParametersSet*`, `OnAfterRender*`, `ShouldRender`, `StateHasChanged`).
- Avoid unnecessary component re-rendering. Throttle high-frequency updates (e.g. streaming) and
  skip work for unchanged data.
- Use asynchronous operations correctly. Never block on `.Result`/`.Wait()`; propagate
  `CancellationToken` to API calls.
- Handle **loading, empty, success, and error** states for every data-driven view. Never show a
  blank screen or a raw exception.
- Dispose resources and subscriptions when necessary (`IDisposable` / `IAsyncDisposable`, JS module
  references, event handlers, timers).
- Avoid duplicated business logic across components; move shared logic into services or helpers.
- Keep JavaScript usage limited to cases where Blazor or existing libraries are insufficient
  (e.g. sticky scroll, clipboard, landing animations). Prefer Blazor and C#.
- Do not use `MarkupString` for untrusted content; Razor encoding is the default and must be kept.

---

## 4. API and Security Standards

- Use existing API contracts and generated clients. Do not invent endpoints.
- **Never invent API endpoints or simulate successful API responses.** If an API is missing,
  document the gap (see §6 and §8) and request approval before proposing Backend changes.
- Handle authentication, authorization, token expiration, and API errors correctly:
  - Tokens are held in server memory and protected session storage; they are never sent to the
    browser as cleartext.
  - The `AuthenticationHeaderHandler` attaches the bearer token, performs proactive refresh, and
    performs at most one replay after a 401.
  - Surface errors through the existing result/message pattern; never leak exception detail.
- Do not expose secrets, tokens, or sensitive information in browser logs, page source, or
  metadata.
- Do not bypass Backend authorization or tenant isolation. The API is the authorization authority;
  UI permission gating is convenience only.
- If a required API does not exist, document the gap and request approval before proposing Backend
  changes.

---

## 5. SEO and Web Standards

All public-facing pages must follow appropriate SEO and modern web standards.

### 5.1 Public vs. private pages

Before any SEO work, identify which pages are publicly accessible and indexable and which require
authentication or must remain private. Baseline classification (see `FRONTEND_ARCHITECTURE.md` for
detail):

- **Public / indexable candidates:** `/` (landing), `/login`, `/register` (auth pages are currently
  marked `noindex`).
- **Private / must not be indexed:** `/home`, `/chat`, `/documents`, `/counter`, `/weather`, and any
  authenticated content, user documents, chat history, and account information.

Re-verify this classification whenever routes change.

### 5.2 HTML and semantic structure

- Use semantic HTML5 elements (`header`, `nav`, `main`, `section`, `article`, `footer`).
- Maintain a logical heading hierarchy (`h1`, `h2`, `h3`, …).
- Use meaningful page titles and descriptive content.
- Use descriptive link text.
- Ensure images have appropriate `alt` attributes (decorative images use `alt=""`).
- Avoid unnecessary HTML elements and invalid markup.

### 5.3 Metadata and search engine optimization

- Provide a unique and meaningful `<title>` for each public page.
- Add an appropriate meta description for each public page.
- Use canonical URLs where applicable.
- Configure Open Graph and social sharing metadata where appropriate.
- Support correct language declarations (`lang`) and Persian/English page metadata.
- Avoid duplicate titles, descriptions, and indexable URLs.
- Use clean, meaningful, and consistent URL structures.
- Add structured data (Schema.org / JSON-LD) only when relevant and accurate; never fabricate
  structured data.

### 5.4 Indexing and crawling

- Review `robots.txt` and sitemap requirements. `wwwroot/robots.txt` exists (Task 0.3); the
  `/sitemap.xml` endpoint publishes only when `Seo:PublicBaseUrl` is configured — see
  `FRONTEND_ARCHITECTURE.md` §9.
- Provide a sitemap for eligible public pages when appropriate.
- Prevent private pages, authenticated content, user documents, chat history, and account
  information from being indexed.
- Do not rely only on client-side UI hiding to protect private content.
- Use appropriate canonical, `noindex`, and robots directives where necessary.
- Never expose private user data through metadata, page source, or public endpoints.

### 5.5 Blazor-specific SEO considerations

- Evaluate the current Blazor hosting and rendering model before implementing SEO changes.
- Determine whether pages are server-rendered, prerendered, or primarily client-rendered.
- Ensure important public page content and metadata are available to search engines as reliably as
  the current architecture permits.
- Do not introduce SSR, prerendering, or major hosting changes without documenting the benefits,
  limitations, and required changes.
- Do not claim a page is fully SEO-friendly without verifying its rendered HTML and metadata.

> **Rendering constraint (Task 0.4):** the app runs as Interactive Server. Routed pages keep
> `prerender: false` because authentication state is restored from `ProtectedSessionStorage`
> (JavaScript interop) inside the circuit. **Only the public Landing page (`/`) is prerendered** on
> the initial request via a landing-only interactive island in `App.razor` (outside the Router, so
> auth/token restoration is never mounted during prerender); its content and `<HeadContent>` are in
> the initial HTML. All other routes render only after the circuit starts. Route metadata (title,
> description, robots, canonical, Open Graph) is rendered server-side for every route by `App.razor`
> from `SeoCatalog` (Task 0.3) and kept in sync client-side by `SeoHeadUpdater`. Extending
> prerendering to other routes must explicitly address the auth/JS-interop constraint and be
> approved.

### 5.6 Performance and accessibility

- Optimize image sizes and loading behavior.
- Avoid unnecessary JavaScript and CSS.
- Use lazy loading for suitable non-critical images.
- Maintain reasonable page loading performance.
- Follow accessibility basics: keyboard navigation, labels, focus visibility, sufficient contrast.
- Follow relevant web standards and avoid deprecated HTML practices.

SEO must not compromise application security, authentication, or the user experience.

---

## 6. Scope Control

- Implement only what is requested by the current task.
- Do not redesign completed pages unnecessarily.
- Do not change the Backend or database without explicit approval.
- Avoid unrelated refactoring.
- Report discovered architectural or technical issues separately instead of silently fixing them.
- If a required API is missing, document the requirement; never implement a fake API.

---

## 7. Strict No-Testing Policy

**The user has intentionally deleted the previous test project. Testing is not wanted at this stage
of development.** This is a mandatory rule for all future Agent tasks until the user explicitly
changes it.

- Do not create a test project.
- Do not recreate the previously deleted test project.
- Do not write or generate unit tests, integration tests, UI tests, end-to-end tests, or any other
  automated tests.
- Do not create, modify, rename, or delete test files.
- Do not add test-related packages, dependencies, or project references.
- Do not introduce test frameworks or testing infrastructure.
- Do not spend time preparing test code or test datasets.
- Do not treat the absence of a test project as a problem that needs fixing.

Agents should focus on implementation, code quality, compilation, and appropriate non-test
verification. Build and compilation checks may be performed when appropriate; report their actual
results honestly.

**Every task report must explicitly state:**

- No tests were written.
- No test project was created or recreated.
- No test files were added or modified.
- Whether a build was executed and its actual result.

Do not claim that functionality has been tested when only compilation or code inspection has been
performed.

---

## 8. Mandatory Documentation After Every Task

Documentation is a mandatory part of every Frontend task, not an optional final step. After every
task, update:

| Document | Path | When |
|---|---|---|
| Frontend Progress | `Docs/Ai/FRONTEND_PROGRESS.md` | **Every task** |
| Frontend Changelog | `Docs/Changelog/FRONTEND_CHANGELOG.md` | **Every task** |
| Frontend Architecture | `Docs/Ai/FRONTEND_ARCHITECTURE.md` | Whenever architecture changes |
| Frontend User Guide | `Docs/Guides/FRONTEND_USER_GUIDE.md` | Whenever user-facing behavior/config changes |

Rules:

- Preserve previous history; append, do not replace.
- Describe the **actual** implementation, not planned functionality. Mark planned items clearly.
- Record known limitations, unresolved issues, and pending manual configuration.
- State the exact recommended next task in `FRONTEND_PROGRESS.md`.

---

## 9. Backend and Database Boundaries

- Frontend tasks must not modify Backend code or database objects without explicit approval.
- If an API is missing, document the requirement instead of implementing a fake API.
- Never execute SQL scripts or modify the database directly.
- If a future approved task requires database changes, generate the necessary SQL scripts for
  manual execution by the user, and update the cumulative database data dictionary and relevant
  SQL Server extended-property documentation when approved changes are introduced.

---

## 10. Plans, Subscription, Purchase and Quota Rules (Task 1.8)

These rules apply to every future change touching plans, purchases, subscriptions or quota UI:

- **Tenant classification is mandatory:** `GET api/account/plans` is tenant-independent and must
  never receive an `X-Tenant-Id` header. `GET api/account/workspaces/current/subscription`,
  `POST api/account/purchases` and `GET api/account/purchases/{id}` are workspace-scoped and must
  receive the selected workspace header through `ITenantContext` /
  `TenantRequestClassifier`. Do not invent endpoints or bypass the classifier.
- **Backend catalog is the only source of plans:** never hardcode plan prices, currencies, billing
  periods, demo duration, limits or quota values in Razor/CSS/JS. Read them from
  `GET api/account/plans` and format returned values. Provisional/test prices and simulated
  payments must be clearly labeled; they are not final commercial pricing.
- **No frontend payment simulation:** Paid plan purchases must go through the Backend Mock Payment
  provider via `POST api/account/purchases`. Never display success before a successful Backend
  response and a succeeded purchase status. Free plans use the same Backend purchase/activation
  contract; Demo plans must never be purchased, activated or faked from the frontend. Payment
  result statuses (`Pending`, `Succeeded`, `Failed`, `Cancelled`, `Expired`) must be handled
  individually and shown from Backend data.
- **Confirmation and duplicate protection:** every activation/purchase requires an explicit
  confirmation step. Guard with an in-flight flag, disable repeated actions while submitting, and
  send a stable idempotency key per confirmation attempt. Only the workspace owner may purchase or
  change the subscription; UI gating is advisory and the Backend remains authoritative (403).
- **Subscription and usage are workspace-scoped:** always clear and reload subscription, latest
  purchase, limits, usage and catalog state on workspace change with CTS cancellation and
  selection/load version guards. Never display stale data from a previous workspace. Show the
  effective subscription state and serviceability returned by the Backend; never assume a
  cancelled, suspended, expired, pending or unavailable subscription still has paid access.
- **All six quota dimensions are required:** `MaxDocuments`, `MaxFileSizeBytes`,
  `MaxTotalStorageBytes`, `MaxMembers`, `MaxChatMessages`, `MaxDocumentUploads`. Display only
  Backend values (limit/used/remaining/period/reset). `0`/non-positive or unserviceable limits are
  **unavailable**, never unlimited. Do not calculate missing resets or quota values. Exhausted
  quotas need readable explanations and an upgrade/renew action linking to `/plans`.
- **Structured quota errors:** preserve and display the Backend `quota` object from failure
  envelopes (including the upload 200 envelope and chat 409 envelope) across services/results.
  Use the shared `QuotaExceededNotice` to show dimension, used, limit, remaining, period, reset
  and recommended action with a link to plans. Do not replace structured quota details with a
  generic error message; keep existing non-quota handling unchanged.
- **Generated client discipline:** the NSwag-generated client must not be edited manually. Add
  adapters/services around it when needed and keep authentication/token refresh/tenant-context and
  Chat streaming behavior unchanged. If the live contract differs, document the exact endpoint,
  request, response and needed Backend correction; do not modify Backend code in frontend tasks.
- **Localization and private-route hygiene:** all new UI strings must exist in both
  `SharedResources.resx` and `SharedResources.fa.resx` with parity, support RTL/LTR and
  light/dark themes, and new private routes must be registered in `SeoCatalog` (`noindex,
  nofollow`) and `robots.txt`.

---

## 11. Anonymous Demo Guest Session Rules (Task 1.11)

These rules apply to every future change touching the anonymous Demo workflow, guest navigation,
`X-Demo-Token`, or the shared HTTP pipeline:

- **Separate guest credential:** the Demo token is a guest credential, never a JWT. Store it only
  in the dedicated protected session-storage key (`RagAssistant.Web.DemoSession`) through
  `DemoSessionPersistence`; keep the live copy in the circuit-scoped `DemoSessionState`. Never use
  `localStorage`, URLs, query strings, logs, analytics, error messages or UI text for the token.
  Never expose it in a component model or snapshot.
- **Never mix credentials:** a request must carry either `Authorization: Bearer ...` or
  `X-Demo-Token`, never both. `AuthenticationHeaderHandler` resolves the demo token only for the
  Backend demo-enabled routes (`DemoRequestClassifier.AllowsDemoToken`), suppresses demo when a
  JWT access token exists, strips `X-Tenant-Id` on Demo requests and strips `X-Demo-Token` on all
  non-Demo requests. Demo requests never send `X-Tenant-Id`; the Backend resolves the Demo
  workspace from the token. Clear Demo state on auth token changes, 401, expiration/inactive
  status, explicit exit, and login transitions.
- **Preserve the authenticated pipeline:** do not alter Bearer token refresh/replay for
  authenticated requests, do not replace the custom SSE streaming client with generated
  `ChatStreamAsync`, and keep tenant classification for authenticated routes unchanged. Demo
  requests are allowed only on Backend-permitted routes: `GET api/demo/availability`,
  `POST api/demo/sessions`, `GET api/demo/sessions/current`, `api/documents/*`, `api/Chat/*`, and
  `GET api/account/workspaces/current/{limits,usage,subscription}` (as declared by the generated
  contract). Any other route must not receive `X-Demo-Token`.
- **Backend authority and status mapping:** treat the Backend as the security boundary and the
  source of availability/expiry/quota data. Map 200 as success, 401 as missing/invalid/expired/
  revoked token (clear guest state immediately, including during streaming, and redirect to a
  safe public page with recovery links), 403 as operation not permitted, 409 as conflict/
  unavailable/already-active with an understandable localized message, 429 as rate-limited, and
  other errors safely. Never start a new Demo session automatically after expiration or bypass
  Backend restrictions; activation must be an explicit user action with an in-flight guard.
- **Client-side route protection is usability only:** Chat and Documents are accessible to
  authenticated users with a workspace or to an active Demo guest; anonymous non-Demo visitors
  are redirected to login. Authenticated-only pages stay `[Authorize]`; guest navigation must
  hide account, organization, usage, subscription purchase, and admin links/actions. Do not
  expose UI operations the Backend rejects. The Backend remains authoritative.
- **Lifecycle without polling:** restore the protected Demo session once per circuit, revalidate
  `GET api/demo/sessions/current` at app/navigation lifecycle points (throttled) and on explicit
  refresh; do not create background polling loops. Client countdowns are display-only and never
  authoritative. Any 401 from a Demo request must end the local session and clear persisted state.
- **Generated client/API discipline:** regenerate the NSwag client from the live Backend Swagger
  using the existing `GenerateApiClient` target; never edit generated files manually. When
  generated methods gain optional `x_Demo_Token` parameters, pass `cancellationToken:` by name
  at call sites so an existing cancellation token is never accidentally sent as a header. Do not
  pass invented placeholder token values; let the handler attach the guest credential.
- **Documentation, localization and scope:** all Demo UI strings belong in both resx files with
  parity; the `/demo` route is private/noindex and disallowed in `robots.txt`; keep the existing
  visual shell, theme tokens, RTL/LTR behavior and responsive patterns. Automated tests remain
  out of scope for frontend tasks.

---

## 12. UI/UX Audit Refinement Rules (Task 1.12)

- **Audit-first, no redesign:** review existing pages against docs and live Backend behaviour;
  fix reproducible defects inside scope; do not add features, rewrite architecture, or perform
  destructive legacy cleanup in an audit task.
- **Generated-contract compatibility:** never edit generated NSwag files manually. If the live
  Backend sends `null` for a generated non-nullable enum (for example
  `CurrentSubscriptionModel.LatestPurchaseStatus`), add a small non-generated partial client
  serializer compatibility setting (or regenerate after contract fix) and keep consumers guarded
  by the contract fields (for example `latestPurchasePublicId`) instead of inventing values.
- **Responsive header contract:** at mobile widths the authenticated/guest session area must wrap
  onto its own row; chips must not be clipped and `document.documentElement.scrollWidth` must not
  exceed the viewport. Preserve desktop layout and existing breakpoints.
- **Bilingual static shells:** components outside the interactive circuit (ReconnectModal,
  LandingLayout error UI) must not hardcode user-facing text. Render both languages with
  `LocalizationService.GetForLanguage` and toggle through `html[lang]` (`.localized-fa` /
  `.localized-en` in `app.css`). Interactive layouts (`EmptyLayout`, `MainLayout`) subscribe to
  `LocalizationService.Changed`.
- **Localized SEO metadata:** `SeoCatalog` owns EN/FA titles/descriptions and OG locale; the
  client `SeoHeadUpdater` must stay language-aware and be mounted in both `Routes` and `Landing`.
  Do not insert placeholder production domains: canonical/OG URLs and the sitemap depend on
  configured `Seo:PublicBaseUrl`; document configuration requirements instead.
- **Backend authority for permissions/quota:** hide UI actions only based on documented token
  claims AND verify Backend responses. A hidden Edit/Delete for an account whose JWT lacks
  `documents.delete` is correct even if it blocks manual verification; record the Backend 403 as
  a provisioning limitation rather than bypassing it.
- **Report Backend blockers honestly:** when a critical API path (such as SSE chat generation)
  fails in the Backend, capture the exact endpoint/status/event evidence, do not fake client-side
  success, and classify verification as blocked/failed. Keep known unresolved limitations (for
  example Q&A ignoring `selectedDocumentIds` for retrieval scoping) explicitly called out.
- **Measurement over guessing:** investigate latency (for example `GetUserChats`) by direct
  Backend measurement before blaming the frontend; preserve bounded existing retries and avoid
  new polling loops. Every audit must update docs plus a report under `Docs/Ai/reviews/` and
  preserve previous history.
