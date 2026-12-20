# Task 1.12 — Frontend UI/UX Audit, Bug Fixes & Browser Verification Report

- **Date:** 2026-12-20
- **Scope:** Audit and refinement of the RagAssistant Blazor frontend after Tasks 1.4–1.11.
  No redesign, no new product features, no Backend source/database/test changes.

## 1. Environment and method

- Frontend: `RagAssistant.Web` run locally at `http://localhost:5004` with the live Backend at
  `https://localhost:7189`.
- Browser verification: headless Chromium via Chrome DevTools Protocol (temporary scripts outside
  the repository). Viewports tested: desktop 1440×900 and mobile 390×844. Light/Dark and EN/FA were
  switched using the existing preference storage.
- Static verification: localization key parity, hardcoded-string scan, build, Swagger/API probes.
- Test-account credentials used locally were not written to repository files, logs, screenshots
  or this report. One temporary audit organization was created through the Account UI to verify
  Free activation and Paid mock purchase without changing the existing test organizations; one
  104-byte audit upload remains in the original test organization because available accounts lack
  `documents.delete` permission (Backend returned 403).

## 2. Overall health assessment

Overall the frontend is coherent, functional and well structured. Authentication, workspace
switching, Demo isolation, Documents upload/details, Plans catalog/selection, Free activation,
Paid mock purchase, Usage updates and EN/FA localization work against the live Backend.

Two real defects were fixed:

1. **High — Workspace subscription failed to deserialize** whenever the Backend returned
   `latestPurchaseStatus: null` (workspaces without a latest purchase, including the Demo
   workspace). The generated DTO declares `PurchaseStatus` as non-nullable, so the generated
   client threw an `ApiException` with HTTP 200 and the UI showed "Failed to load current
   workspace subscription." This broke `/usage` and the subscription card on `/plans`.
2. **Medium — Guest header overflowed/clipped on mobile.** The Demo status chip was positioned
   beyond the 390 px viewport (left 389 / right 598). Fixed with a full-row wrapping guest session
   in the existing responsive breakpoint; verified all header controls fit within the viewport.

Additional polish/localization fixes were completed (ReconnectModal, layout error UI, Error
page warning, English SEO titles/descriptions/OG locale). Remaining serious outstanding item is a
Backend defect: `POST /api/Chat/ChatStream` returns HTTP 200 `text/event-stream` with
`event: error` / `"An error occurred while generating the response."` for authenticated chat
queries; this blocks successful SSE, cancellation, citations and document-context verification.

## 3. Findings and fixes

| # | Severity | Area | Finding | Evidence / disposition |
|---|----------|------|---------|------------------------|
| 1 | High | Subscription/Usage/Plans | Null `latestPurchaseStatus` in `GET /api/account/workspaces/current/subscription` caused generated-client deserialization failure (ApiException HTTP 200); `/usage` displayed error and subscription card failed. | Fixed without editing generated code by adding `RagAssistant.Client/Serialization/Client.Serialization.cs` partial client serializer settings with a `PurchaseStatus` converter (null → default enum, UI guards using purchase public id). Verified `/usage` and `/plans` load subscription without error and Free/Paid flows show updated subscription. |
| 2 | Medium | Guest mobile layout | Demo chip and guest session actions overflowed the mobile viewport (header clipping). | Fixed in `MainLayout.razor.css` (`app-session` full row, wrap, min-width, chip ellipsis, guest link mobile sizing). Headless 390 px check: all header controls within viewport, scrollWidth = innerWidth. |
| 3 | Medium | Reconnect modal | Reconnect dialog was hardcoded English (known pending item) and scoped CSS contained malformed nested `&[open]` block. | Fixed: bilingual static-shell spans using `LocalizationService.GetForLanguage`, new EN/FA `Reconnect.*` keys, global `html[lang]` toggle, valid `#components-reconnect-modal[open]` rule, focus-visible style, responsive max width. Verified FA/EN visible text with modal opened. |
| 4 | Medium | SEO / localization | Page titles/descriptions/OG locale stayed Persian for English preference; Landing did not mount `SeoHeadUpdater`, so its title never updated on language change. | Fixed: `SeoPageMetadata` English fields + `GetTitle/GetDescription`, `SeoCatalog` English metadata and `GetOpenGraphLocale`, `SeoHeadUpdater` language-aware + initialized + subscribed to `Loc.Changed`, mounted in Landing. Verified EN landing title/description/og:locale en_US and EN login title/description/robots. |
| 5 | Low | Static/error UI localization | `EmptyLayout`/`LandingLayout` error UI and `Error.razor` development warning were hardcoded English; existing `Error.DevWarning`/`Error.DevDetails` keys were unused. | Fixed with existing/new `ErrorUi.*` and `Error.DevWarning`/`Error.DevDetails` keys; EmptyLayout subscribes to language changes; LandingLayout uses bilingual static spans. |
| 6 | Low | Demo status / guest docs | Verified that the mobile Documents table is wider than the viewport but is contained in `.documents-table-wrap { overflow-x: auto; }`; not a layout overflow defect. | No change required. Wrapper fits viewport; table scrolls horizontally in its container. |
| 7 | Low | Landing mobile overflow detector | Inactive testimonial slides are translated 50 px outside the carousel with opacity 0; detector flagged them but `.landing-page` clips horizontal overflow. | No visible defect; no change. |
| 8 | High (Backend) | Chat SSE | `POST /api/Chat/ChatStream?operation=1` returns 200 SSE with `event: error` and `data: "An error occurred while generating the response."`; chat UI shows the backend error, marks turn not persisted. | Documented, not worked around. Raw probe evidence in section 5. Successful streaming, cancellation, citations and document-context verification are blocked by this Backend defect. |
| 9 | Medium (Backend/permissions) | Documents permissions | Seeded owner/admin tokens contain only `chat.create/read` and `documents.create/read`; `DELETE /api/documents/{id}` returns 403. Frontend correctly hides Edit/Delete for these accounts (no defect). | Documented as Backend provisioning gap; delete verified through Demo guest flow where Backend permits it. One audit upload remains (cleanup 403). |
| 10 | Low (deferred) | Account security UI | Backend has `POST api/auth/change-password` and `POST api/auth/logout-all`; no frontend UI exists. | Incomplete feature, not an audit regression; deferred to a separate task to avoid adding unrelated functionality. |
| 11 | Low (deferred) | Legacy template pages | `/counter` and `/weather` remain authenticated legacy template pages with hardcoded English text; not in nav/sitemap, disallowed in robots. | Intentional deferred legacy cleanup; no destructive cleanup in this audit. `/Error` text was localized. |
| 12 | Info | Production SEO config | `Seo:PublicBaseUrl` is empty; canonical/OG URLs omitted and `/sitemap.xml` returns 503 with an explicit configuration message. | Expected per contract; no placeholder domain inserted. Documented required configuration: set `Seo:PublicBaseUrl` to the verified absolute production origin; add sitemap URL comment handled. |
| 13 | Info | `GetUserChats` latency | Direct live Backend probes: first call 137 ms, subsequent calls 43–45 ms; frontend has only intentional bounded 400 ms retry delay after first turn to resolve new conversation id. Earlier 7–20 s observations were not reproducible and are attributed to Backend cold/transient state, not Frontend/network. | No frontend fix required. |

## 4. Pages reviewed

Public: Landing, Login, Register, Plans (guest), Demo.
Authenticated: Home, Chat, Documents, Account, Organization, Usage, Plans (authenticated).
Demo guest: activation from `/demo`, Landing and `/plans`; guest header/nav; Chat; Documents
(empty list, upload, details, delete); Demo status/limits/usage; Exit/recovery; route protection.
Also reviewed static shells: `MainLayout`, `NavMenu`, `EmptyLayout`, `LandingLayout`,
`ReconnectModal`, `SeoHeadUpdater`, `Error`, localization resources and robots.

## 5. Verification evidence

### Verified successfully (live browser/API)
- **Build:** `dotnet build RagAssistant.Web.csproj` → 0 warnings, 0 errors.
- **Localization:** 926 EN / 926 FA keys, zero missing referenced keys, zero parity differences;
  Register required-field validation shows localized Persian messages.
- **Auth/workspace:** Owner login success; workspace list loads Personal + Org A; switch to Org A
  updates active workspace; Account page renders; Organization page renders 3 members for owner;
  logout returns to `/login`. Full reload intentionally resets workspace selection (documented
  circuit-scoped design, not a regression).
- **Subscription fix:** `/usage` loads current subscription/limits/usage with no error; `/plans`
  loads catalog and subscription; current plan badge shows active plan.
- **Documents:** Authenticated Documents list renders; upload dialog accepts a real file; upload
  success notice (#48) appears; document appears in list; details dialog shows type, size, date,
  status, visibility; details footer correctly hides Edit/Delete for the test account whose JWT
  lacks `documents.delete` (Backend DELETE also returns 403).
- **Demo upload/delete:** Demo activation reaches guest Chat; Documents opens; real file upload
  (#49) succeeds and appears; details shows Delete; confirmation deletes the file and list clears;
  Demo exit returns to ended state.
- **Demo header isolation (capturing proxy):** availability and `POST demo sessions` send no
  `X-Demo-Token`, no `Authorization`, no `X-Tenant-Id`; `current`, `GetUserChats`, `documents`,
  `limits`, `usage` send `X-Demo-Token` only (no Authorization/tenant). All checks passed.
- **Demo mobile layout:** at 390×844, guest brand/preferences/chip/Login/Register/Exit all fit
  inside viewport, document scrollWidth = viewport width; Documents table is inside horizontal
  scroll wrapper and page has no outside overflow.
- **Plans/purchase/usage:** live catalog `Free` (free), `Demo` (demo), `RA UI Test Basic` (paid,
  purchasable, mock), `RA UI Test High` (paid); default selection = Free; Account UI creates and
  selects a new organization; Free activation succeeds (`plans-result is-success`, subscription
  Free); Paid `RA UI Test Basic` purchase succeeds with `paymentProvider: mock` and
  `isTestTransaction: true`; Usage page reflects the updated plan with no error.
- **SEO/static shell:** EN landing title/description/OG locale update interactively; EN login
  title/description/robots update; ReconnectModal shows Persian copy in FA and English copy in EN;
  no browser runtime exceptions in audit scripts.
- **Robots/sitemap:** robots.txt includes private route disallows including `/demo`; sitemap 503
  explicit "configure Seo:PublicBaseUrl" message (expected, no domain invented).
- **Chat error handling:** backend SSE error event is surfaced in chat alert; user message marked
  not saved in history; no frontend exception/crash.

### Failed / blocked / not verified
- **Failed (Backend defect): successful chat SSE streaming.** Raw API `POST
  /api/Chat/ChatStream?operation=1` with valid Bearer + tenant returns **200
  `text/event-stream; charset=utf-8`** then **`event: error` / `data: "An error occurred while
  generating the response."`**. Browser Chat displays that SSE error. Cancellation, sources/
  citations, conversation switching during streaming and document-context Q&A behavior could not
  be verified because no stream is generated. Previous Backend limitation (Q&A ignores
  `selectedDocumentIds` for retrieval restriction) remains unresolved and is not claimed as
  working.
- **Blocked (Backend permissions/test data): authenticated document delete/edit; quota-exceeded
  behavior.** Available accounts lack `documents.delete`/`documents.update` JWT claims; Backend
  delete returns 403. Upload quota exhaustion was not forced to avoid filling shared test quota;
  quota UI/error mapping remains static-reviewed and existing.
- **Blocked (Backend defect): demo successful streaming** — uses the same `ChatStream` path and
  provider configuration; only the 401 streaming recovery path was previously verified.
- **Not exercised:** session access-token expiry/refresh flow (no expiry triggered; existing flow
  unchanged), registration submission (validation only; no extra account created), Paid plan
  cancel/expiry edge cases, live upload status indexing wait beyond observed indexed document,
  Light/Dark full-page visual screenshot review (layout metrics/theme attributes checked; image
  inspection not available in this environment), production SEO deployment config.

## 6. Fixes applied and files changed (Task 1.12)

- `RagAssistant.Client/Serialization/Client.Serialization.cs` (new): partial generated client
  serializer settings with null-tolerant `PurchaseStatus` converter.
- `Components/Layout/MainLayout.razor.css`: mobile header guest/authenticated session wrapping and
  overflow fix; mobile guest link sizing.
- `Components/Layout/ReconnectModal.razor` + `.razor.css`, `Localization/LocalizationService.cs`,
  `wwwroot/app.css`, both resx files: bilingual ReconnectModal, `GetForLanguage`, static language
  toggle CSS, CSS nesting/focus fixes.
- `Components/Layout/EmptyLayout.razor`, `Components/Layout/LandingLayout.razor`,
  `Components/Pages/Error.razor`, both resx files: localized error UI/development warning.
- `Seo/SeoPageMetadata.cs`, `Seo/SeoCatalog.cs`, `Components/Seo/SeoHeadUpdater.razor`,
  `Components/Pages/Landing.razor`: English metadata, localized title/description/OG locale,
  Landing head updater mount.
- Documentation: `Docs/Ai/FRONTEND_RULES.md`, `ARCHITECTURE.md`, `PROGRESS.md`,
  `Docs/Guides/FRONTEND_USER_GUIDE.md`, `Docs/Changelog/FRONTEND_CHANGELOG.md`, this report.
- No generated client file was manually edited; no Backend/database/test files were touched.

## 7. Deferred items

- Account security UI (change password / logout all) — Backend endpoints exist; separate feature
  task required.
- Legacy `/counter`, `/weather`, template assets and Error page styling cleanup — separate safe
  cleanup task.
- Production SEO configuration — set `Seo:PublicBaseUrl` to the verified production origin and
  publish sitemap after domain verification.
- Backend chat generation provider fix, document permission provisioning, and optional
  Backend-provided conversation id to remove bounded post-turn conversation polling.
- Raw role slug display (`organization_owner`) in Account/Organization badges could be mapped to
  localized labels in a future polish task.

## 8. Automated tests

No test project or test file was created, restored, modified, renamed, or deleted; no testing
framework/dependency was installed or executed; no automated test command was run. Verification
was limited to build/static checks, direct API probes and manual headless-browser workflows.
