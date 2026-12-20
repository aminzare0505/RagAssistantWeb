# RagAssistant Frontend — Changelog

> Append-only. Add a new entry after every task; never delete previous entries.
> Format: Task ID, title, date, summary, files created/modified, API integrations,
> breaking changes, known issues.

---

## [Task 1.12] Comprehensive Frontend UI/UX Audit, Bug Fixes & Browser Verification
- **Date:** 2026-12-20

### Summary
Audited public, authenticated and anonymous Demo pages against the live Backend, fixed a
high-priority subscription deserialization defect, a mobile guest header overflow defect, and
multiple localization/SEO/static-shell issues. Verified auth/workspace, document upload/details,
Demo upload/delete/header isolation, plans/Free activation/Paid mock purchase/usage, localized SEO
metadata, and ReconnectModal. Chat successful SSE remains blocked by a Backend generation error
returning HTTP 200 with `event: error` ("An error occurred while generating the response.").

### Fixes
- Added non-generated partial client serializer compatibility (`Client.Serialization.cs`) so
  `latestPurchaseStatus: null` no longer breaks `/usage` and `/plans` subscription loading.
- Fixed mobile guest/authenticated header wrapping and Demo chip overflow at 390 px.
- Localized ReconnectModal and static layout/error UI (EN/FA, `GetForLanguage`, `html[lang]`
  toggle), fixed malformed reconnect CSS nesting/responsive width/focus styling.
- Localized page SEO metadata/OG locale and made `SeoHeadUpdater` language-aware; mounted in
  Landing.
- Documented Backend SSE defect, document permission provisioning gap, transient `GetUserChats`
  latency measurement, and remaining production SEO/legacy/security-UI items.

### Files changed
- `RagAssistant.Client/Serialization/Client.Serialization.cs` (new)
- `Components/Layout/MainLayout.razor.css`, `Components/Layout/ReconnectModal.razor` + `.razor.css`,
  `Localization/LocalizationService.cs`, `wwwroot/app.css`
- `Components/Layout/EmptyLayout.razor`, `Components/Layout/LandingLayout.razor`,
  `Components/Pages/Error.razor`, `Seo/SeoPageMetadata.cs`, `Seo/SeoCatalog.cs`,
  `Components/Seo/SeoHeadUpdater.razor`, `Components/Pages/Landing.razor`
- `Resources/SharedResources.resx`, `Resources/SharedResources.fa.resx`
- Docs: `FRONTEND_RULES.md`, `FRONTEND_ARCHITECTURE.md`, `FRONTEND_PROGRESS.md`,
  `FRONTEND_USER_GUIDE.md`, `FRONTEND_CHANGELOG.md`, and
  `Docs/Ai/reviews/Task1.12-Frontend-UIUX-Audit-2026-12-20.md`

### Known issues / limitations
- Backend `POST api/Chat/ChatStream` returns SSE error event with no generated response; successful
  streaming/cancellation/citations/document-context verification blocked.
- Test owner/admin accounts lack `documents.delete`/`documents.update`; Backend returns 403, UI
  correctly hides actions; one 104-byte audit upload remains for admin cleanup.
- Account security UI missing (Backend change-password/logout-all exist) — deferred feature.
- Production `Seo:PublicBaseUrl` not configured; canonical/OG URLs omitted and `/sitemap.xml`
  returns 503 explicit configuration message; no placeholder domain added.
- Legacy `/counter`/`/weather` template routes deferred.

### Verification
- Build succeeded (0 warnings, 0 errors); localization parity 926/926, no missing keys.
- Manual headless-browser and direct API verification performed; full evidence in
  `Docs/Ai/reviews/Task1.12-Frontend-UIUX-Audit-2026-12-20.md`.
- No automated tests were created, modified, restored, or executed.

---

## [Task 1.11] Frontend Anonymous Demo Guest Integration
- **Date:** 2026-12-20

### Summary
Integrated the Task 1.10 anonymous Demo Session backend into the existing Blazor frontend:
regenerated the NSwag client, added circuit-scoped Demo state/service with protected session-storage
token handling, central `X-Demo-Token` propagation through the shared HTTP/streaming pipeline,
guest Chat/Documents access and route guarding, guest navigation/header actions, `/demo` recovery/
status page, `/plans` anonymous Demo trial integration, Landing Demo discovery, EN/FA localization,
SEO/robots updates and documentation. Existing authenticated, workspace, Free/Paid purchase and
custom streaming behavior was preserved. No Backend files, database scripts, generated files
(manual edits), test projects or test files were created/modified; no automated tests were run.

### Files created
- `RagAssistant.Web/Demo/DemoResult.cs`, `DemoApiResults.cs`, `DemoSessionPersistence.cs`,
  `DemoEndReason.cs`, `DemoRequestClassifier.cs`, `DemoFormat.cs`, `DemoSessionState.cs`,
  `IDemoSessionService.cs`, `DemoSessionService.cs`, `DemoExtensions.cs`.
- `RagAssistant.Web/Components/Demo/DemoAccessCard.razor` (+ `.razor.css`).
- `RagAssistant.Web/Components/Pages/Demo.razor` (+ `.razor.css`).

### Files modified
- `RagAssistant.Client/Generated/RagAssistantApiClient.cs` (regenerated with
  `dotnet msbuild RagAssistant.Client.csproj -t:GenerateApiClient`).
- `Program.cs`, `Components/_Imports.razor`, `Authentication/AuthenticationHeaderHandler.cs`,
  `Tenancy/TenantRequestClassifier.cs`, `Documents/DocumentService.cs`, `Chat/ChatService.cs`,
  `Account/PlanUsageService.cs`, `Account/SubscriptionService.cs`;
  `Components/Layout/MainLayout.razor` (+ `.razor.css`), `NavMenu.razor`;
  `Components/Pages/Chat/Chat.razor`, `ChatDocumentPicker.razor`, `Documents.razor`,
  `Plans.razor` (+ `.razor.css`), `Landing.razor`; `Seo/SeoCatalog.cs`; `wwwroot/robots.txt`;
  `wwwroot/css/landing-theme.css`; `Resources/SharedResources.resx`,
  `Resources/SharedResources.fa.resx`; `FRONTEND_RULES.md`, `FRONTEND_ARCHITECTURE.md`,
  `FRONTEND_PROGRESS.md`, `FRONTEND_USER_GUIDE.md`, `FRONTEND_CHANGELOG.md`.

### API integrations
- `GET api/demo/availability` (anonymous; no demo/auth/tenant header).
- `POST api/demo/sessions` (explicit guest activation; no existing demo/auth/tenant header;
  409 conflict/429 rate-limit surfaced).
- `GET api/demo/sessions/current` (`X-Demo-Token` only; validates active/expired/revoked state).
- Existing document list/detail/update/delete, chat conversation list/details/custom streaming,
  current-workspace limits/usage/subscription reads now receive `X-Demo-Token` only when a Demo
  guest is active and never receive `X-Tenant-Id` or `Authorization` simultaneously.
- Backend 401 on any Demo request (including `POST api/Chat/ChatStream`) clears local Demo state
  and redirects to `/demo?ended=1` with recovery/Login/Register actions.

### Verification
- Build: `dotnet build RagAssistant.Web.csproj` succeeded (0 warnings, 0 errors).
- Live Backend direct probes + headless browser UI verification (15 checks passed) + local proxy
  header/401/409 verification; see `FRONTEND_PROGRESS.md` Task 1.11 for exact results.
- No automated tests were created, restored, modified, renamed, deleted, or executed.

### Known issues / limitations
- Protected session storage is per-tab; new tabs require a new Demo session; storage-unavailable
  environments fall back to circuit memory.
- Backend 401 does not distinguish expired vs revoked; UI message selection uses last server expiry
  for wording and treats Backend 401/`IsActive=false` as authoritative.
- Backend returned 429 after repeated manual Demo activations; frontend maps and displays it and
  does not retry automatically.
- Existing generated subscription DTO rejects the live Demo `latestPurchaseStatus: null`;
  `/demo` displays limits/usage instead of subscription UI.

### Testing
No automated tests were created or executed (explicit restriction). Build and manual/browser/API
verification only.

---

## [Task 1.8] Frontend Plans, Subscription, Purchase & Usage Integration
- **Date:** 2026-12-20

### Summary
Implemented the complete frontend subscription workflow against the running Backend: live plan catalog
(`/plans`), plan comparison, default/preselected metadata, current-plan highlighting, confirmation
dialog, Free/Demo/Paid awareness, Backend-authoritative purchase/activation, purchase result/details,
simulated Mock Payment notice, subscription dashboard on `/usage`, six-dimension quota UX with
percentages/exhausted explanations/upgrade links, structured quota error notices across uploads,
members and chat streaming, and workspace-isolated reloads. Frontend-only: no Backend source, database,
SQL, generated NSwag file or test project changes; no automated tests written or executed.

### Pages and components
- **Added `/plans`** (`Components/Pages/Plans.razor` + `.razor.css`): workspace-gated page with
  Backend catalog cards, Free/Demo/Paid badges, current/default badges, price/currency/billing period,
  validity duration, configured limit rules for all six dimensions, Demo session notes, comparison
  table, selected-plan summary, confirmation dialog (focus management + Escape), in-flight/double-submit
  protection, idempotency key, purchase result panel, pending-status refresh, success/error/quota
  notices, owner/Demo-workspace gating and responsive RTL/LTR theme styling.
- **Updated `/usage`** (`Components/Pages/Usage.razor` + `.razor.css`): new subscription dashboard card
  (plan name/code/type, subscription state, serviceability, start/end dates, billing period from
  catalog/latest purchase, source, latest purchase summary and full purchase details, state notices,
  view/upgrade/change/renew action), six quota dimensions with percentage badges, multi-rule rows,
  zero/unavailable explanations, exhausted explanation + upgrade/renew link, structured quota notices
  for load failures, and workspace-change clearing/reload.
- **Added shared quota UI** (`Components/Account/QuotaExceededNotice.razor` + `.razor.css`): displays
  localized dimension, used/limit/remaining, period/start/end/next reset, recommended action, clear
  explanation and `/plans` action from `QuotaExceededDetail`.
- **Updated error surfaces:** Documents upload dialog shows structured quota notice instead of generic
  message when quota detail exists; Organization add-member form shows structured quota notice; Chat
  streaming shows dismissible structured quota notice instead of generic composer error. Non-quota
  handling preserved.
- **Navigation/SEO:** `NavMenu` adds Plans link; Account active-workspace card adds Plans link;
  `SeoCatalog` adds `/plans` (`noindex, nofollow`, not indexable); `robots.txt` disallows `/plans`.
- **Localization:** added keys for plans, quota notices, subscription states/sources, purchase fields,
  and usage states to both `SharedResources.resx` and `SharedResources.fa.resx`; 184 new keys each,
  parity verified at 840 keys each with no missing keys used by code.

### Actual API endpoints integrated
- `GET api/account/plans` via `PlansGETAsync` — **tenant-independent** (classifier returns
  TenantIndependent; no `X-Tenant-Id` attached).
- `GET api/account/workspaces/current/subscription` via `SubscriptionGETAsync` — **tenant-scoped**
  (`X-Tenant-Id` required via existing tenant pipeline).
- `POST api/account/purchases` via `PurchasesPOSTAsync` with `CreatePurchaseRequest { PlanCode,
  IdempotencyKey }` — **tenant-scoped**; used for Free activation and Paid purchase.
- `GET api/account/purchases/{id}` via `PurchasesGETAsync` — **tenant-scoped**; used to retrieve actual
  purchase state after submission and for the latest purchase shown on `/usage`.
- Existing `GET api/account/workspaces/current/limits` and `.../usage` preserved and extended with
  quota-aware results.
- Live Swagger at `https://localhost:7189/swagger/v1/swagger.json` was inspected; the generated client
  already contained matching plan/purchase/subscription/quota DTOs and operations, so it was **not**
  regenerated or manually edited.

### Plan catalog and default selection behavior
- All catalog plans are displayed with live Backend name, description, type, price, currency, billing
  period/months, configured legacy limits and rules; no prices/quotas are hardcoded.
- Default selection uses `IsDefaultSelection` from Backend when present; otherwise selects Free if
  available, then a purchasable Paid plan, then the first catalog plan. Selection is UI-only and never
  activates a plan. Demo plans show available session/interval rule information; the catalog currently
  returns no fixed Demo expiry timestamp, which is noted in UI copy.

### Free, Demo and Paid purchase workflows
- **Free:** uses `POST api/account/purchases` (Backend returns Succeeded, `paymentProvider=none`,
  `isTestTransaction=false`); confirmation states no payment transaction is created. No fake payment.
- **Paid:** shown with provisional test/demo pricing warning; confirmation explicitly labels the
  simulated Mock Payment test transaction; only plans with Backend `isPurchasable=true`, price > 0,
  currency, billing period and months are enabled in UI; success shown only after a successful Backend
  response and `PurchaseStatus.Succeeded`; failed/cancelled/expired states render Backend failure fields
  and never claim activation; pending allows refreshing purchase status.
- **Demo:** displayed in catalog with Demo notice but never purchasable/activatable from the page
  (Backend rejects Demo purchases with `Demo plans cannot be purchased or activated through this
  workflow.`); no fake transaction or activation.
- Owner-only gating in UI for non-owner members and Demo workspaces, consistent with Backend 403.

### Subscription dashboard
- Shows current plan name/code/type, subscription state/status, activation/start date, expiration date
  (or explicit no-expiration text), billing period, subscription source, latest purchase id/status and
  full latest-purchase details when `GetPurchaseAsync` succeeds, serviceability badge, state
  explanations for Unavailable/Pending/Suspended/Cancelled/Expired, and Upgrade/Change/Renew action
  linking to `/plans`. Reflects Backend effective access; never assumes paid features for non-serviceable
  or inactive states.

### All six quota dimensions and displayed fields
- `MaxDocuments`, `MaxFileSizeBytes`, `MaxTotalStorageBytes`, `MaxMembers`, `MaxChatMessages`,
  `MaxDocumentUploads` are shown from Backend usage/limit data with used, limit, remaining, percentage,
  ARIA progress bar, source, period type, period start/end, next reset, clamped system maximum, and
  multiple rule rows per dimension (e.g. daily + calendar month). Byte values use binary units; counts
  use invariant grouping; dates use Jalali/Gregorian Asia/Tehran formatting. `0`/non-positive or
  unserviceable quotas are shown as unavailable (never unlimited); exhausted quotas show a readable
  explanation and upgrade/renew action; missing values are never guessed and resets are only displayed
  from Backend fields.

### Structured quota error handling
- Added `QuotaExceededParser` to parse the additive `quota` object from Backend envelope/error bodies;
  `AccountResult`, `DocumentResult`, `ChatResult`, `ChatServiceException`, `ChatStreamingException` and
  `DocumentUploadApiResult` now carry `QuotaExceededDetail`. Document upload 200 failure envelope,
  typed exception responses, organization member add failures and Chat 409 stream failures preserve
  quota details. UI shows structured quota notice (dimension, used/limit/remaining, period/reset,
  recommended action, plans link) instead of a generic error when quota details are present. Existing
  non-quota error paths unchanged.

### Workspace isolation
- `TenantRequestClassifier` now classifies `GET api/account/plans` as tenant-independent and
  `api/account/purchases*` as tenant-required; `api/account/workspaces/current*` remains tenant-required.
- `/plans` and `/usage` subscribe to `ActiveWorkspaceChanged`, cancel in-flight loads, increment
  load/selection versions, clear previous workspace catalog/subscription/latest purchase/usage/errors/
  confirmation/result state and discard stale responses. Purchase results are cleared on workspace
  change; no cross-workspace leakage.

### Live API verification results (2026-12-20; Backend at `https://localhost:7189`)
- **Test records created (API only; no existing data modified/deleted; credentials/tokens not stored in
  source or docs):** account `ra_ui_sub_test_20261220120229` (user ID 7, Personal workspace
  `1b746845-3dd3-497f-8907-231a4be6aa26`), organization `RA-UI-Subscription-Test-Org-20261220120229`
  (tenant `1e7c0fb5-791e-4ceb-b03a-8d2952d79f5c`), member account
  `ra_ui_member_test_20261220120229` (user ID 8, added to org with default `user` role), and quota
  test account `ra_ui_quota_test_20261220120715`.
- **Catalog:** HTTP 200 without tenant header; 3 plans (`free` Free, `ra-high` Paid, `ra-basic` Paid),
  all `isDefaultSelection=false`; Free rules verified; both Paid plans returned `priceAmount=0`,
  `billingPeriodType=0`, `billingPeriodMonths=null`, `isPurchasable=false`; no Demo plan present.
- **Initial subscription/usage:** Personal workspace returned Free (state=1, source=1, serviceable,
  start date, no end, latest purchase empty); usage returned all six dimensions including multi-rule
  rows for chat messages and document uploads with periods/resets.
- **Free flow [Live API Verified]:** `POST api/account/purchases { planCode: "free" }` → HTTP 200
  `isSuccess=true`, purchase status 2 (Succeeded), provider `none`, `isTestTransaction=false`;
  `GET api/account/purchases/{id}` returned the same record; subscription then reported latest purchase
  id/status 2; limits/usage returned Free limits/serviceable.
- **Paid flow [Pending / Blocked by plan configuration]:** no purchasable Paid plan exists. Attempt
  against `ra-high` returned HTTP 400 `The request is invalid.` / errors
  `["This plan is not available for purchase."]`; UI correctly disables Paid plans with incomplete
  pricing and shows the reason. Mock Payment provider purchase could not be completed without
  configuring pricing on a Paid plan through supported platform APIs.
- **Demo flow [Pending]:** no Demo plan exists in the live catalog; UI displays Demo metadata only
  when present and never activates Demo plans. Backend purchase workflow rejects Demo plans (code
  inspection).
- **Structured quota error [Live API Verified]:** upload of a 3 MiB PDF to Personal Free workspace
  (2 MiB MaxFileSizeBytes) returned HTTP 200 `isSuccess=false`, message `The file exceeds the
  workspace file-size limit.`, and `quota` object `{ dimension: "MaxFileSizeBytes", currentUsage:
  3145728, limit: 2097152, remaining: 0, periodType: "Current", isExhausted: true,
  recommendedAction: "RenewPlan" }`, matching the parser/notice contract.
- **Tenant isolation [Live API Verified]:** `GET api/account/purchases/{personalPurchaseId}` using the
  organization tenant header returned HTTP 404 `The purchase was not found.`.
- **Owner restrictions [Live API Verified]:** member added to organization; member listed the
  organization workspace with `isOwner=false`; member `GET subscription` succeeded (HTTP 200);
  member `POST api/account/purchases` returned HTTP 403 `Only the workspace owner can purchase or
  change the workspace subscription.`.
- **UI/browser:** no browser automation or runtime UI interaction was performed; rendering/interaction
  behavior is static/build verified only. The live Backend contract and JSON envelopes were verified
  over HTTP.

### Backend issues / gaps (documented, not modified)
1. `PlanCatalogItemModel` does not expose explicit Demo duration/expiration timestamp fields; only
   rule period/interval fields are available. UI shows available Demo session rules and notes the
   missing fixed expiry rather than inventing one. If explicit demo expiry metadata is required, add
   fields to the catalog contract/Backend response.
2. Existing Paid plans (`ra-basic`, `ra-high`) have no pricing/billing period and
   `isPurchasable=false`; `POST api/account/purchases` returns HTTP 400 with
   `This plan is not available for purchase.` until configured through supported platform APIs.
3. No Demo plan exists in the current live catalog; Demo purchase is intentionally unsupported by
   `POST api/account/purchases` (Backend returns validation error). No Demo workspace creation API
   exists in the frontend scope.
4. No dedicated frontend API is available to list purchase history; only `GET purchases/{id}` and the
   latest purchase id/status in the subscription are available, so `/usage` fetches the latest purchase
   by id.

### Files added
- `RagAssistant.Web/Account/QuotaExceededParser.cs`
- `RagAssistant.Web/Account/ISubscriptionService.cs`
- `RagAssistant.Web/Account/SubscriptionService.cs`
- `RagAssistant.Web/Account/SubscriptionNotifier.cs`
- `RagAssistant.Web/Components/Account/QuotaExceededNotice.razor`
- `RagAssistant.Web/Components/Account/QuotaExceededNotice.razor.css`
- `RagAssistant.Web/Components/Pages/Plans.razor`
- `RagAssistant.Web/Components/Pages/Plans.razor.css`

### Files modified
- `RagAssistant.Web/Account/AccountFormat.cs`, `AccountResult.cs`, `AccountApiResults.cs`,
  `AccountService.cs`, `OrganizationService.cs`, `PlanUsageService.cs`
- `RagAssistant.Web/Documents/DocumentResult.cs`, `DocumentService.cs`, `DocumentUploadApi.cs`
- `RagAssistant.Web/Chat/ChatResult.cs`, `ChatService.cs`, `ChatServiceException.cs`
- `RagAssistant.Client/Streaming/ChatStreamingClient.cs`, `ChatStreamingException.cs`
- `RagAssistant.Web/Tenancy/TenantRequestClassifier.cs`
- `RagAssistant.Web/Program.cs`, `Components/_Imports.razor`
- `RagAssistant.Web/Components/Layout/NavMenu.razor`
- `RagAssistant.Web/Components/Pages/Account.razor`, `Usage.razor`, `Usage.razor.css`,
  `Documents.razor`, `Organization.razor`
- `RagAssistant.Web/Components/Pages/Chat/Chat.razor`, `Chat.razor.css`
- `RagAssistant.Web/Seo/SeoCatalog.cs`, `wwwroot/robots.txt`
- `RagAssistant.Web/Resources/SharedResources.resx`, `SharedResources.fa.resx`
- Documentation: `Docs/Ai/FRONTEND_RULES.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
  `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Guides/FRONTEND_USER_GUIDE.md`,
  `Docs/Changelog/FRONTEND_CHANGELOG.md`

### Build/verification
- **Build Verified:** `dotnet build RagAssistant.Web.csproj --nologo -v minimal` → **Build succeeded,
  0 Warning(s), 0 Error(s)**.
- **Static Verified:** localization key parity 840 EN/840 FA with 0 missing keys used by code;
  `TenantRequestClassifier` classification; no generated NSwag file modified; no Backend/database/SQL
  files modified.
- **Live API Verified:** catalog/subscription/limits/usage reads, Free purchase + purchase GET +
  subscription refresh, owner 403 restriction, cross-tenant purchase 404, structured quota upload
  refusal response.
- **Pending/Blocked:** live Paid Mock Payment purchase (requires Paid plan pricing configuration),
  live Demo plan display/activation (no Demo plan in catalog), browser-level UI interaction/rendering.

### Testing
- No automated tests were written, modified, deleted or executed; no test project was created,
  recreated or modified; no testing frameworks/packages were added. Only build and permitted live HTTP
  integration checks were performed.

---

## [Task 1.5] Complete Chat Experience & Main User Workflow
- **Date:** 2026-12-18

### Summary
Completed and hardened the existing Chat workflow while preserving the custom SSE streaming
architecture and shared auth/refresh/tenant pipeline. Fixed composer draft loss/double-submit,
enabled conversation/new-chat switching while streaming with cancellation + stale-turn guards,
cleared stale document selections on conversation/workspace/catalog changes, corrected failed-turn
persistence state, fixed asynchronous source-name re-rendering with accurate unavailable labels,
improved markdown table styling/date localization/accessibility, and added transparent
document-scope messaging. No Backend/database/SQL/generated-client changes; no automated tests.

### Changes
- **Composer (`ChatComposer.razor`)**: local `_isSending` guard; clears input immediately before
  sending (preserves drafts typed during streaming); keeps textarea usable; disables duplicate
  submit; Enter/Shift+Enter IME-safe handler unchanged.
- **Conversation navigation (`Chat.razor`, `ChatSidebar` behavior)**: selecting another conversation
  or starting a new chat during streaming cancels the active CTS and advances `_turnVersion`/
  `_loadVersion`; stale turns/completions/polls/finally blocks cannot overwrite the new
  conversation or append stale messages/errors. Sidebar/new-chat actions no longer disabled during
  streaming. `StartNewChat` invalidates in-flight message loads.
- **Workspace/context isolation**: workspace switch and conversation changes cancel active streams
  and clear messages/conversations/source names/selected documents; stale responses are discarded.
- **Document selection**: selecting a conversation or new chat clears selected documents;
  `ChatDocumentPicker` clears stale selections on document-catalog changes; only eligible
  (`ChatDocuments.IsRetrievable`, statuses 2/5) document snapshots are forwarded as
  `selectedDocumentIds`; scope note explains Q&A vs document-operation behavior.
- **Failed/cancelled/empty turns**: both user and assistant messages are marked `IsPersisted=false`
  on cancellation/error/empty response so they are excluded from subsequent request history
  (matching Backend behavior that persists only fully completed turns).
- **Sources**: `_documentNamesRevision` passed through `ChatMessage`→`ChatSources` and compared in
  `ChatMessage.ShouldRender` (plus sources reference comparison) so async document-name lookups
  re-render reliably; `ChatSources` distinguishes unknown (`DocumentId` null), unresolved fallback
  (`Document #id`), and failed lookup (`SourceUnavailable` with id). No invented names/pages/links.
- **UI/accessibility/localization**: markdown tables styled (bordered scroll wrapper, header/cell
  spacing); conversation sidebar dates use `AccountFormat.Date` (Jalali/Gregorian, Asia/Tehran);
  sidebar toggle aria label reflects show/hide state; updated `Chat.UI.EmptyHint2` and added
  `Chat.UI.HideSidebarAria`, `Chat.UI.SourceUnavailable`, `Chat.Picker.ScopeNote` (EN/FA parity
  656 keys each).

### API operations used (unchanged signatures)
- `GetUserChatsAsync` (`GET api/Chat/GetUserChats`), `GetChatDetailsAsync`
  (`GET api/Chat/GetChatDetails`), custom SSE `ChatStream` (`POST api/Chat/ChatStream` with
  `conversationId`, `title`, repeated `selectedDocumentIds`, numeric `operation`) via existing
  `ChatStreamingClient` (not generated `ChatStreamAsync`), plus existing `DocumentsGETAsync`
  (picker) and `GetDocumentAsync` (source names).

### Verification
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` → **Build succeeded, 0 errors,
  0 warnings**.
- **Live read-only API checks (no data created):** `GetUserChats` HTTP 200 for `amin` (4
  conversations, 0.1 s) and Org A `ra_ui_owner_a` (0); `GetChatDetails` HTTP 200 for existing
  conversation (4 messages, 0 sources); missing conversation id HTTP 404
  `Conversation was not found.`; missing `X-Tenant-Id` HTTP 400; `ChatStream` empty history with
  tenant HTTP 400 `Conversation history cannot be empty.`; cross-tenant Chat list HTTP 404.
- **Static/build only:** live SSE token streaming/source rendering after a complete turn (no new
  conversation created), UI interaction/rendering, browser-level verification.
- **Tests:** No tests were written, modified, deleted or executed; no Test Project created or
  recreated.

### Backend limitations / known issues
- No conversation rename/delete or message edit/delete endpoints; no streaming source event.
- `selectedDocumentIds` are used by document operations (Summarization implemented; Analysis/
  KeyPoints return 501); Q&A still uses general RAG retrieval and is not restricted to selected
  documents — UI copy and docs state this.
- Persisted history request body is limited to messages currently loaded in the UI page; very long
  conversations require “Show earlier messages” before older messages are sent as context.
- No browser/E2E verification performed; streaming live turn deferred to browser review.

### Files added/modified
- Modified: `Components/Pages/Chat/ChatComposer.razor`,
  `Components/Pages/Chat/ChatSidebar.razor`, `Components/Pages/Chat/Chat.razor`,
  `Components/Pages/Chat/ChatMessage.razor`,
  `Components/Pages/Chat/ChatMessage.razor.css`,
  `Components/Pages/Chat/ChatSources.razor`,
  `Components/Pages/Chat/ChatDocumentPicker.razor`,
  `Resources/SharedResources.resx`, `Resources/SharedResources.fa.resx`.
- Documentation: `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
  `Docs/Changelog/FRONTEND_CHANGELOG.md`, `Docs/Guides/FRONTEND_USER_GUIDE.md`.
- No files created; no Backend/generated-client changes.

---

## [Task 1.4] Account, Workspace, Organization & Usage Management
- **Date:** 2026-12-18

### Summary
Implemented the Account/Workspace, Organization/Members and Plan/Usage experience (pages, services,
navigation, SEO/robots, EN/FA localization with Jalali dates) and provisioned a realistic
multi-user, multi-organization test environment through supported Backend APIs. No Backend,
database/SQL or generated-client files were modified; no automated tests were written/executed.
Credentials for newly created accounts are provided only in the task final report and are not
stored in the repository or documentation.

### Implemented functionality
- **Services (`RagAssistant.Web/Account/`)**: `AccountService` (create organization with 3–200/control
  validation + envelope/API/transport error mapping); `OrganizationService` (members list, add
  existing user by ID with optional roles, replace roles, remove, assignable-role catalog filtered
  to the Backend tenant-role policy); `PlanUsageService` (limits + usage); `AccountFormat` (labels,
  bytes/counts, Jalali calendar for `fa` / Gregorian for `en` using Asia/Tehran, explicit
  `Unavailable`); `AccountResult`/`AccountApiResults`; `WorkspaceRoles` helper (organization
  detection, roles, manage-members heuristic for seeded `organization_owner`, matching Backend
  policy).
- **`/account` page**: signed-in identity (username, user ID, optional email, global roles,
  collapsible global permissions), active workspace card (name/type/owner/member/roles/public ID),
  available workspace list with switch buttons reusing `ITenantContext.SelectAsync`, refresh, and
  create-organization form (calls `POST api/tenants`, refreshes context, selects new organization).
  No rename/archive/delete controls (Backend endpoints absent).
- **`/organization` page**: Personal-workspace explanation; permission-denied state for roles
  without `organization_owner`; organization summary; member list (userName, membership ID,
  status, owner/role badges, joined date); add-existing-user form (numeric user ID, optional role
  checkboxes when catalog accessible, default-role note, no fake invite); role editor when
  `GET api/roles` accessible (disabled with explanation on 403); remove with inline confirmation
  (owner/self protected); loading/error/retry/empty states; Backend messages; CTS/version guards
  and workspace-switch cache clearing.
- **`/usage` page**: plan name/code/serviceability/source/validity/period; six-dimension limits and
  usage cards with used/limit/remaining; progress bar + ARIA only when both usage and limit are
  known and serviceable; exhausted vs unavailable badges; clamped system-max note; period/next
  reset only from Backend values; unserviceable explanation; internal plan-management/no-payment
  note; loading/partial-error/retry and workspace-switch invalidation.
- **Navigation/SEO/localization**: NavMenu adds Account, Organization, Plan & Usage; `SeoCatalog`
  adds noindex private entries; `robots.txt` disallows new routes; 166 new EN/FA keys (653 total
  keys each, exact parity; all 168 used keys present).

### Actual Backend API contracts used/verified
- `GET api/account/workspaces`, `GET api/account/workspaces/current`, `POST api/tenants`
  (`CreateOrganizationRequest { name }`).
- `GET/POST api/tenants/current/members`, `PUT api/tenants/current/members/{membershipId}/roles`,
  `DELETE api/tenants/current/members/{membershipId}` (Organization workspaces only; tenant
  permissions `members.view`/`members.manage`).
- `GET api/roles` (global `roles.read` only; returns paged RoleModel; observed `permissionKeys`
  empty); `POST api/roles`, `DELETE api/roles/{id}`, `POST api/roles/{id}/permissions` used only
  for provisioning discovery.
- `GET api/account/workspaces/current/limits`, `GET .../usage` (dimensions 1–6, period types 1–6,
  source 0–4, serviceability).
- Provisioning-only admin APIs: `PUT api/platform/plans/{code}`,
  `PUT api/platform/tenants/{tenantPublicId}/subscription`, `POST api/auth/register`,
  `GET api/users`.

### Test environment provisioned (API only; no SQL/DB edits)
- **Users** (passwords only in final report): `ra_ui_owner_a` (ID 4; owner of Org A), 
  `ra_ui_admin_a` (ID 5; non-owner workspace admin in Org A with `organization_owner` role; member
  in Org B with `user` role), `ra_ui_member_a` (ID 6; member in Org A with `user` role; owner of
  Org B). Existing `amin` unchanged: one Personal workspace, `admin` global role,
  `isServiceable=false`.
- **Organizations**: `RA-UI-Test-Org-A` (`92345d03-6e6e-4775-8070-150d5dc7ff86`, owner
  `ra_ui_owner_a`, 3 members, plan `ra-basic`) and `RA-UI-Test-Org-B`
  (`593b941c-c23a-4462-9e75-aa0708e1a842`, owner `ra_ui_member_a`, members
  `ra_ui_member_a`+`ra_ui_admin_a`, plan `ra-high`).
- **Plans**: `ra-basic` (RA UI Test Basic): MaxDocuments 10; MaxFileSizeBytes 5,242,880 (5 MB);
  MaxTotalStorageBytes 26,214,400 (25 MB); MaxMembers 5; MaxChatMessages 100; MaxDocumentUploads 5.
  `ra-high` (RA UI Test High): 1000 docs; 52,428,800 (50 MB) file; 536,870,912 (512 MB) storage;
  50 members; 20,000 chat messages; 500 uploads. No `free` plan created (amin Personal remains the
  unserviceable scenario); no tenant overrides applied.
- **Role limitation discovered**: `POST api/roles/{id}/permissions` rejected tenant permissions
  for a custom role with HTTP 400 `Tenant permissions can only be granted to a platform tenant
  role.`; custom role `ra workspace admin` was deleted after using the seeded non-owner
  `organization_owner` role for the admin test account.
- No test documents, conversations, or additional organizations/users were created.

### Live verification (Backend reachable)
- **Passed (live API)**: workspace discovery for all 4 accounts (1/2/3/3 workspaces);
  Org A/B current/limits/usage with correct headers; tenant isolation (`owner_a`+Org B → 404;
  missing header → 400; tenant-independent workspaces without header → 200); Org A members 200 for
  owner_a and non-owner admin_a, 403 for member_a; Org B members: owner_a non-member 404, member_a
  owner 200, admin_a member 403; unauthorized remove/role update 403; missing member
  removal 404; plans `ra-basic`/`ra-high` limits and usage serviceable with 6 dims; `amin`
  Personal limits `isServiceable=false` with 0 usage dims; role catalog amin 200
  (`admin,Manager,organization_owner,user`), owner_a/admin_a 403; user registration/org creation
  APIs exercised during provisioning.
- **Static only**: browser rendering/interactions for new pages, workspace-switch cache isolation
  visually, role edit UI (disabled for managers due 403 catalog), Jalali date visual rendering.
- **Blocked/Failed**: custom tenant role with tenant permissions (Backend policy 400); tenant
  manager role catalog/effective permissions (403/no endpoint); email invitation/user lookup;
  organization rename/archive/delete; member paging/suspend.

### Files created
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/AccountResult.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/AccountApiResults.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/IAccountService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/AccountService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/IOrganizationService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/OrganizationService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/IPlanUsageService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/PlanUsageService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Account/AccountFormat.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/WorkspaceRoles.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Pages/Account.razor` (+ `.razor.css`)
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Pages/Organization.razor` (+ `.razor.css`)
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Pages/Usage.razor` (+ `.razor.css`)

### Files modified
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Program.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/_Imports.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Layout/NavMenu.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Layout/NavMenu.razor.css`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Seo/SeoCatalog.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/wwwroot/robots.txt`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Resources/SharedResources.resx`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Resources/SharedResources.fa.resx`
- `Docs/Ai/FRONTEND_PROGRESS.md`
- `Docs/Ai/FRONTEND_ARCHITECTURE.md`
- `Docs/Changelog/FRONTEND_CHANGELOG.md`
- `Docs/Guides/FRONTEND_USER_GUIDE.md`

### Known issues / limitations
- Tenant managers cannot list role catalog (`GET api/roles` needs global `roles.read`), so role
  selection/editing is disabled with explanation; add-member (default role) and remove work.
- Custom tenant admin roles cannot receive tenant permissions; only seeded `organization_owner`
  can. UI management role heuristic relies on this current Backend policy.
- Add member requires numeric internal user ID; no invitation/email/user search; no org settings/
  rename/archive/delete; no member paging/suspend.
- No browser verification; no payment/plan-change UI (plan changes internal); account security
  (change password/logout-all) not implemented; Jalali dates added for new pages only.
- `amin` Personal left unserviceable intentionally (no `free` plan created).

### Build/verification
- `dotnet build RagAssistant.Web.csproj --no-incremental` → **Build succeeded, 0 errors,
  0 warnings**.
- Live HTTP checks were controlled manual integration checks; credentials/tokens never printed or
  stored outside memory; no SQL/database actions.
- Swagger reachable and all relevant operations/DTOs verified.

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added, modified, deleted or executed.
- No tests were executed.

---

## [Task 1.3] Complete Document Management & Backend Integration
- **Date:** 2026-12-18

### Summary
Completed the document management feature against the live Backend contract: listing/details with
visibility, metadata update with valid visibility, multipart upload through a small upload-only
adapter over the existing authenticated/tenant HTTP pipeline, deletion with backend result message,
upload cancellation, processing status display, client-side current-page filters, and Chat document
picker visibility/eligibility/catalog-refresh integration. No Backend, database/SQL or generated
client files were modified; no automated tests were written or executed.

### Actual API contract verified (live Swagger + Backend controller/DTO/validator)
- `GET api/documents` supports `search` (file name), `page`, `pageSize` only; returns
  `ApiResponse<DocumentDtoPagedResult>`. No server-side status/type/visibility filter or sorting.
- `GET api/documents/{id}` returns details; inaccessible/missing → 404.
- `POST api/documents` multipart fields: `Type` (1 PDF, 2 Word, 3 Excel, 4 Text, 5 CSV), `FileName`,
  optional `CollectionName`, optional `SizeInBytes`, `Visibility` (1/2), required `File`. Returns
  HTTP 200 anonymous `{isSuccess, message, id, errors}` for both success and application failure
  (no 200 schema in Swagger).
- `PUT api/documents/{id}` JSON with nullable visibility (null preserves; 1/2 valid; 0 rejected),
  returns `ApiResponse<DocumentDto>`; 400/401/404 etc.
- `DELETE api/documents/{id}` returns `ApiResponse<bool>`; 404 missing/inaccessible, 409 conflict.
- `DocumentDto`: id/type/status/fileName/collectionName/sizeInBytes/visibility/creationDate.
  Statuses: 1 Uploaded, 2 Indexed, 3 Failed, 4 Processing, 5 Processed, 6 Deleting.
- Visibility enum verified: `Private=1`, `Organization=2`.
- Backend file rules: extension/name/collection validation; effective file size from workspace plan
  (system max 100 MB, default plan 10 MB); frontend transport guard 100 MB.

### Contract mismatch findings and resolution
All four Task 1.0 findings were rechecked and remain in live Swagger/generated client:
1. Generated `DocumentsPOSTAsync` throws on null `visibility`/`file` despite backend optional form fields.
2. Generated upload returns `Task`, discarding the backend's anonymous 200 envelope.
3. Generated method requires `collectionName`; backend treats it optional.
4. Generated `UpdateDocumentRequest.Visibility` is non-nullable enum default `0`; backend validates
   nullable 1/2 and rejects 0; Swagger lacks nullable metadata.

**Decision:** NSwag regeneration cannot safely resolve these (no upload 200 response schema; no
nullable update schema; regeneration cannot produce a typed upload response and would churn
unrelated code). Therefore:
- Added a small upload-only adapter (`IDocumentUploadApi`/`DocumentUploadApi`) reusing the existing
  `CircuitHttpClient` auth/refresh/tenant handler pipeline, exact multipart field names, omitted
  optional collection, valid visibility, real file stream/filename/content-type, cancellation, and
  tolerant parsing of the confirmed anonymous envelope. Generated files untouched; generated
  `DocumentsPOSTAsync` is unused.
- Update keeps the generated PUT but always sends a valid explicit visibility (1/2), preserving the
  existing effective visibility when the user does not change it (never 0).
- Delete/list/details keep generated client calls; shared error mapping now carries server success
  messages for delete and backend validation/conflict messages.
- Proposed Backend change (not applied): declare a typed upload 200 response or return typed 4xx
  failures and mark update visibility nullable in OpenAPI.

### Implemented functionality
- **Listing:** active-workspace documents with name, type, size, status, **visibility**, creation
  date, collection, actions; loading/empty/error/retry preserved; visibility also visible inline on
  narrow screens.
- **Details:** `GetDocumentAsync` refresh; displays visibility label/description.
- **Search/filtering/pagination:** server search by file name + server pagination unchanged; added
  client-side status/type/visibility filters over currently loaded page only, resetting page to 1
  and reloading page 1 on filter change; counts (“Showing X of Y on this page” + server total),
  scope hint, clear filters, filtered-empty state. No fake server filters.
- **Upload:** real multipart flow via adapter; Private default; Organization disabled with hint in
  Personal workspaces; client validation of file presence/type/size/collection/visibility;
  duplicate-submit guard; Cancel upload via CTS (also cancelled on workspace switch/dispose);
  indeterminate upload state (no reliable progress reporting); displays backend message + ID and
  queued-processing note; refreshes list; does not claim indexed.
- **Update:** edit fileName, collectionName and visibility; type/size preserved read-only; visibility
  validation/preservation; workspace version guards; list refresh; catalog notification.
- **Delete:** confirmation, real endpoint, backend result message, 403/404/409/5xx handling, list
  refresh/page adjustment, catalog notification. No reindex endpoint added (unsupported).
- **Statuses:** real Backend statuses displayed; uploaded docs show Uploaded not Indexed.
- **Chat picker:** displays visibility in items and selected chips; eligibility remains status
  2/5 only; preserves multi-select and SSE unchanged; refreshes/disposes stale cache on catalog
  events; offers Load More when a page has no eligible docs but more pages exist; workspace change
  clears selection/picker cache.
- **Visibility helper:** `DocumentVisibilityInfo` centralizes 1/2 mapping, validation, labels,
  descriptions, CSS classes; backend remains access-control authority.
- **Localization:** 23 new EN/FA keys (487 keys each, parity maintained); search placeholder and
  empty-search text corrected to file-name-only search.

### Live verification results
- Backend/Swagger reachable; login HTTP 200; workspace Personal selected; logout 200.
- Passed live: document list with tenant header HTTP 200 (`totalCount=0`); list without tenant
  header HTTP 400; search HTTP 200 empty; missing-id details/update/delete HTTP 404
  (`Document was not found.`); upload multipart request with exact fields reached Backend limits
  gate and returned HTTP 200 `{isSuccess:false, message:"The workspace document limits are
  unavailable; the upload was refused.", errors:null}` (confirms request field shape, optional
  collection acceptance, visibility 1 acceptance, and 200 application-failure envelope).
- Blocked: upload success, real update/delete, Organization visibility live check (no document
  created, no plan/limits seeded, only Personal workspace; no extra org/user created).
- Static only: Chat picker UI interaction/visibility rendering/refresh (no eligible documents/no
  browser), client-side filters, upload cancellation UI.
- Test data created: **none** (temporary local text file outside repo removed; no documents,
  users or organizations).

### Files created
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/DocumentUploadApi.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/DocumentUploadReceipt.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/DocumentVisibilityInfo.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/DocumentCatalogNotifier.cs`

### Files modified
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/DocumentUpload.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/DocumentResult.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/DocumentService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/IDocumentService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Program.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Pages/Documents.razor` (+ `.razor.css`)
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Chat/ChatDocuments.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Pages/Chat/ChatDocumentPicker.razor` (+ `.razor.css`)
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Resources/SharedResources.resx`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Resources/SharedResources.fa.resx`
- `Docs/Ai/FRONTEND_PROGRESS.md`
- `Docs/Ai/FRONTEND_ARCHITECTURE.md`
- `Docs/Changelog/FRONTEND_CHANGELOG.md`
- `Docs/Guides/FRONTEND_USER_GUIDE.md`

### API integrations
- Existing generated `DocumentsGETAsync`, `GetByIdAsync`, `DocumentsPUTAsync`, `DocumentsDELETEAsync`
  retained; upload uses dedicated adapter over the existing circuit HTTP pipeline. No new endpoints,
  no generated-client modifications, no Backend changes.

### Breaking changes
- None to page design/SSE streaming. Internal `IDocumentService.UploadAsync` return changed to
  `DocumentResult<DocumentUploadReceipt>` and `UpdateMetadataAsync` now requires visibility; DI adds
  `IDocumentUploadApi` and `IDocumentCatalogNotifier`.

### Known issues / limitations
- Upload success/real update/delete remain unverified live because Backend workspace plan/limits are
  unseeded (upload refused with HTTP 200 failure envelope); no test document created.
- Filters apply only to the loaded server page; no server-side status/type/visibility filters,
  sorting, download/preview or reindex endpoint.
- Upload progress is indeterminate (no reliable byte-progress); cancellation implemented.
- Organization visibility behavior in an Organization workspace not live-tested (only Personal
  workspace available); UI disables Organization there.
- No browser-based UI verification; multipart 401 replay remains unsupported by design.

### Verification
- `dotnet build RagAssistant.Web.csproj --no-incremental` → **Build succeeded, 0 errors,
  0 warnings** (previous `DocumentService` CS8625 warning resolved).
- Controlled live HTTP checks performed with the supplied account via runtime-only credentials;
  passwords/tokens were not printed, documented, or stored outside memory. No SQL/database actions.

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added, modified, deleted or executed.
- No tests were executed; live HTTP checks were controlled manual integration checks only.

---

## [Task 1.2] Tenant Context, Workspace Selection & Live Backend Integration
- **Date:** 2026-12-18

### Summary
Implemented the complete frontend tenant-context infrastructure, workspace discovery/selection
UI and selective `X-Tenant-Id` propagation for normal and streaming requests, and verified the
integration live against the running Backend (`https://localhost:7189`, Swagger reachable).
No Backend, database/SQL, generated-client or test files were modified.

### Implemented functionality
- **Tenant context (`Tenancy/`)**: scoped `TenantSelectionState`/`ITenantSelection` (minimal active
  GUID holder; breaks the `IClient → handler → context → IClient` cycle) and
  `ITenantContext`/`TenantContextService` with workspace list, status
  (`NotLoaded/Loading/Loaded/Failed`), localized error, selection version, `Changed` and
  `ActiveWorkspaceChanged` events, `EnsureLoadedAsync`/`RefreshAsync`, validated `SelectAsync`,
  `ClearSelection`, and session cleanup on `TokensChanged` (logout/failed refresh/user change).
- **Workspace discovery/selection**: `WorkspacesAsync` after authentication; validates non-empty
  GUID `TenantPublicId`; retains existing selection only if present; auto-selects only a single
  verified workspace; multiple workspaces require explicit selection; empty list shows no-workspace
  state; never assumes Personal; no tenant-switch API; selection kept in circuit/tab memory only
  (no URL/localStorage).
- **Selective header propagation**: `TenantRequestClassifier` classifies all requests in
  `AuthenticationHeaderHandler`:
  - Tenant-independent (36 Swagger operations): `api/auth/*`, `GET api/account/workspaces`,
    `POST api/tenants`, `api/platform*`, `api/roles*`, `api/permissions*`, `api/users*`,
    `api/test*` — removes any `X-Tenant-Id`.
  - Tenant-required (15 operations): `api/documents*`, `api/Chat*`,
    `api/account/workspaces/current*` (current/limits/usage), `api/tenants/current/members*` —
    reads current selection at request time, replaces existing header with GUID, throws
    `TenantContextRequiredException` before send when missing.
  - Unclassified current Swagger operations: 0; unknown paths fail closed.
  - `DocumentService`/`ChatService` map `TenantContextRequiredException` to localized
    `Workspace.Msg.SelectionRequired`.
- **Normal/streaming clients**: unchanged shared `AuthenticationHeaderHandler` chain; custom SSE
  `ChatStreamingClient` untouched and receives `X-Tenant-Id`; 401 replay clone preserves request
  headers (including tenant) and Task 1.1 rejected-token single-flight behavior.
- **Workspace UI**: `WorkspaceSwitcher` in authenticated header (loading/error/empty/placeholder/
  active states); `WorkspaceStatePanel` (loading, error + retry, no workspace, workspace choice
  cards with type/owner); `MainLayout` loads workspaces after auth and gates `/documents` and
  `/chat` when no workspace is active while Home, preferences and logout stay accessible.
- **Cache isolation/stale responses**: Documents, Chat and `ChatDocumentPicker` subscribe to
  `ActiveWorkspaceChanged`; clear document/conversation/message/detail/source-name/selected-document
  caches, cancel in-flight list/search/stream work, reset dialogs/paging/errors, and reload under
  the new workspace. Selection/load versions discard responses started for another workspace; old
  chat streams cannot overwrite the new workspace; picker resets/closes on switch. Logout/session
  invalidation clears workspace state and pages.
- **Localization**: 33 new EN/FA resource keys for workspace UI/errors (parity maintained).

### Live verification (Backend reachable)
- Test account logged in (HTTP 200, access+refresh tokens present); one valid workspace:
  `amin (Personal)`, public id `98714204-5f35-442f-aee7-f3b906a0c1f3`, type 1, owner true.
- **No test organization, additional user, documents or conversations were created** (Section 4
  not needed because a workspace existed).
- Passed live: workspace discovery (200); current workspace with header (200); missing header
  (400); foreign workspace GUID (404); documents list with/without header (200/400); chat list with
  header (200, ~9.6 s observed) and without header (400); limits/usage (200, `isServiceable=false`,
  empty limits/dimensions — no plan seeded); ChatStream empty-history with header (400 validation
  message) vs without header (400 tenant-required; no data created); logout (200) and
  refresh-after-logout (401).
- Static only / Blocked: browser ProtectedSessionStorage restore, in-app refresh rotation, UI
  workspace switcher interaction, actual SSE token streaming (no turn created), multi-workspace
  switching/cache observation (only one workspace available; no extra org created), tenant header
  inspection in-browser. Details in `FRONTEND_PROGRESS.md` Task 1.2 verification table.

### Files created
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/TenantRequestClassifier.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/TenantContextRequiredException.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/ITenantSelection.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/TenantSelectionState.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/TenantContextStatus.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/WorkspaceResult.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/ITenantContext.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/WorkspaceDisplay.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/TenantContextService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Tenancy/TenancyExtensions.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Layout/WorkspaceSwitcher.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Layout/WorkspaceSwitcher.razor.css`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Layout/WorkspaceStatePanel.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Layout/WorkspaceStatePanel.razor.css`

### Files modified
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Authentication/AuthenticationHeaderHandler.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Program.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Documents/DocumentService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Chat/ChatService.cs`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/_Imports.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Layout/MainLayout.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Layout/MainLayout.razor.css`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Pages/Documents.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Pages/Chat/Chat.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Components/Pages/Chat/ChatDocumentPicker.razor`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Resources/SharedResources.resx`
- `RagAssistant.Web/RagAssistant.Web/RagAssistant.Web/Resources/SharedResources.fa.resx`
- `Docs/Ai/FRONTEND_PROGRESS.md`
- `Docs/Ai/FRONTEND_ARCHITECTURE.md`
- `Docs/Changelog/FRONTEND_CHANGELOG.md`
- `Docs/Guides/FRONTEND_USER_GUIDE.md`

### API integrations
- Uses existing generated `WorkspacesAsync` (`GET api/account/workspaces`); no new endpoints,
  request models, generated-client changes or Backend changes. All tenant-scoped calls now carry
  `X-Tenant-Id`; tenant-independent paths do not.

### Breaking changes
- None to public UX/page layout; authenticated header now includes a workspace selector and
  `/documents`/`/chat` require an active workspace selection (or show selection/no-workspace state).
- Internal `AuthenticationHeaderHandler` constructor now takes `ITenantSelection`; DI extension
  `AddRagAssistantTenancy()` added to `Program.cs`.

### Known issues / limitations
- Workspace selection is per-circuit/tab and memory-only (reload re-discovers; single workspace
  auto-selected, multiple require selection).
- Multiple-workspace switching and browser UI/ProtectedSessionStorage/SSE streaming were not
  live-verified (only one workspace available; no browser; no chat turn created). Backend chat
  listing measured ~9.6 s; limits/usage returned unserviceable/empty (no plan seeded).
- Pre-existing document upload/update visibility contract defects remain (Task 1.4/1.5 scope);
  effective tenant-permission endpoint still absent; account/organization/plan UIs still missing.
- Unclassified API routes fail closed; update classifier when generated routes change.

### Verification
- `dotnet build RagAssistant.Web.csproj --no-incremental` → **Build succeeded, 0 errors,
  1 warning** (pre-existing `CS8625` at `Documents/DocumentService.cs:95`).
- Live HTTP checks executed with the supplied account via the Backend contract (credentials/tokens
  not printed, not persisted outside memory, not saved to files/docs). No browser was used.
- Swagger fetched and all 51 path/method operations matched the classifier (0 unclassified).

### Testing
- No tests were written.
- No test project was created or recreated.
- No test files were added, modified, deleted or executed.
- No tests were executed; live HTTP checks were controlled manual integration checks only.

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
