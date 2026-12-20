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
   Landing LTR mirror stylesheet. **Task 1.0 (2026-12-18)** added a backend-integration assessment
   only (no application code changed). The current Backend contract (verified from the generated
   NSwag client plus targeted Backend controllers/middleware/docs; live Swagger at
   `https://localhost:7189` was unreachable) requires an `X-Tenant-Id` workspace selection on all
   document, chat, current-workspace, limits/usage and organization-member routes. The frontend has
   no tenant context or workspace-selection UI yet, so those screens cannot complete API calls.
   Document upload/update also hit generated-client/contract mismatches. Authentication
   (login/refresh/logout/registration) is tenant-independent and connected in code.
   **Task 1.1 (2026-12-18)** verified the authentication/session implementation statically against
   the generated client and Backend `AuthController`/DTO/claim definitions and fixed four concrete
   defects (register treated as an authenticated API call, redundant forced refresh during
   concurrent 401 replay, unhandled refresh timeout, and content-header duplication in request
   replay). Both HTTP clients remain on the shared authentication handler chain and are ready for
   selective `X-Tenant-Id` propagation in Task 1.2. Live Backend/Swagger remained unreachable, so
   no live login/refresh smoke test or browser verification was performed.
   **Task 1.2 (2026-12-18)** implemented the complete frontend tenant-context infrastructure and
   workspace discovery/selection UI: circuit-scoped `ITenantContext`/`TenantContextService`
   (validated workspace list, active `TenantPublicId` GUID, selection version, change events,
   logout/session invalidation), selective `X-Tenant-Id` propagation in the shared
   `AuthenticationHeaderHandler` for both normal and streaming clients, fail-fast missing-tenant
   blocking, header workspace switcher, loading/error/empty/selection/no-workspace panel,
   workspace-route gating, and cache clearing/stale-response guards in Documents, Chat and the
   chat document picker. The Backend was reachable in Task 1.2: login, workspace discovery/current,
   tenant-scoped Documents/Chat/Limits/Usage, missing-tenant 400, foreign-workspace 404, Chat
   validation without creating data, and logout/refresh revocation were live-verified. Only one
   workspace existed for the test account, so no test organization/user was created.
   **Task 1.3 (2026-12-18)** completed document management integration: listing/details with
   visibility, client-side filters over the loaded page (status/type/visibility; server supports
   only search + paging), multipart upload through a small upload-only adapter over the shared
   authenticated/tenant HTTP pipeline, metadata update with explicit valid visibility, deletion with
   backend message, upload cancellation, processing-status display, and Chat document picker
   visibility/eligibility/catalog-refresh integration. Live HTTP checks passed for login, tenant
   header propagation, document list/search (empty), missing-document details/update/delete 404s,
   and upload request field/envelope handling; upload success was **blocked** by the Backend's
   unseeded workspace document limits (`The workspace document limits are unavailable; the upload
   was refused.`), so no test document was created. Build is clean (0 warnings).
   **Task 1.4 (2026-12-18)** implemented the Account/Workspace, Organization/Members and Plan/Usage
   pages with services and services-localized Persian/English strings (653 keys each), Jalali
   date formatting for the new views, navigation/SEO/robots updates, and provisioned a realistic
   multi-user test environment through supported APIs: three new accounts (`ra_ui_owner_a`,
   `ra_ui_admin_a`, `ra_ui_member_a`), two organizations (`RA-UI-Test-Org-A` basic plan,
   `RA-UI-Test-Org-B` high plan), and two plans (`ra-basic`, `ra-high`). Live API verification passed
   for one/multiple workspaces, owner/non-owner admin/member roles, limits/usage (serviceable
   basic/high vs unserviceable existing `amin` Personal), member listing authorization (200/403),
   mutation authorization (403) and cross-tenant isolation (404/400). No passwords or tokens were
   written to docs; new-account credentials are reported only in the task final response.
   **Task 1.5 (2026-12-18)** completed the Chat user workflow while preserving the custom SSE
   streaming client: input now clears/guards immediately without wiping drafts during streaming;
   conversation/new-chat switching cancels the active stream and stale turns are discarded by turn
   versions; selected documents reset on conversation/workspace switch and document-catalog changes
   and only eligible documents are sent; failed/cancelled/empty turns are marked unsaved (no phantom
   history); source name resolution re-renders reliably and distinguishes unresolved/unavailable
   documents; markdown tables styled; conversation dates use Jalali/Gregorian `AccountFormat`;
   document-scope note clarifies that Q&A still searches the workspace knowledge base while
   selected documents are used by document operations (Summarization; Analysis/KeyPoints remain
   501). Build clean (0 warnings); live read-only API checks passed for conversation list/details
   (4 existing `amin` messages, 0 sources), 404 missing conversation, 400 missing-tenant/empty
   history, Org A empty list, and cross-tenant 404; no Chat data was created.
   **Task 1.8 (2026-12-20)** implemented the complete plans/subscription/purchase/quota frontend
   workflow against the live Backend: `/plans` catalog/comparison/default preselection/confirmation
   dialog and Backend-authoritative Free/Paid/Demo-aware purchase workflow with simulated Mock Payment
   notice; subscription dashboard and six-dimension quota UX with percentages/exhausted explanations
   and upgrade links on `/usage`; structured `QuotaExceededNotice` across upload/chat/member/usage
   errors; workspace-isolated reloads and tenant-classifier updates. Live verification passed for
   catalog/subscription/limits/usage, Free activation + purchase GET, structured quota refusal,
   non-owner 403 and cross-tenant purchase 404. Live Paid Mock Payment and Demo plan verification
   remain pending because current Paid plans have no pricing/purchasable configuration and no Demo plan
   is seeded in the live catalog. Build clean (0 warnings, 0 errors); EN/FA resource parity 840/840.
2. **What has been completed?** See "Completed baseline", "Backend integration assessment (Task 1.0)",
   "Tenant Context & Workspace Integration (Task 1.2)", "Document Management Integration (Task 1.3)",
   "Account, Organization & Usage Management (Task 1.4)", "Chat Experience & Main Workflow (Task 1.5)",
   "Plans, Subscription, Purchase & Usage Integration (Task 1.8)" and "Task 0.2"–"Task 1.8" below.
3. **What is still incomplete?** The Backend exposes no tenant-scoped role catalog (GET api/roles
   requires global `roles.read`), so workspace managers cannot list/choose role IDs in the UI;
   role-change controls are implemented but disabled with an explanation for them, while add-member
   (default role), remove and member listing work. Custom tenant roles cannot receive tenant-scoped
   permissions (only seeded `organization_owner` can), so the test "Admin" uses the non-owner
   `organization_owner` membership role. Other Backend gaps remain: email invitations/user lookup,
   organization rename/archive/delete, member paging/suspend, effective tenant-permission endpoint,
   server-side document filters/reindex/download, Chat Analysis/KeyPoints (501), usage history,
   subscription status in tenant limits. Task 1.8 now provides subscription status/dashboard, plan
   catalog/purchase workflow, structured quota errors and live Free activation; live Paid Mock Payment
   purchase and Demo plan display/activation remain pending because the current Paid plans have no
   pricing/purchasable configuration and no Demo plan is seeded in the live catalog. Account security
   (change-password/logout-all) UI is not implemented. No browser verification was performed; UI interaction/rendering is static only,
   while API behavior was live-verified. Chat live **SSE token streaming** and source-citation
   rendering still require browser/manual end-to-end verification (read-only list/details/404/
   validation checks passed in Task 1.5; no conversation created). Existing pending items remain
   (`ReconnectModal` translation, production SEO configuration, legacy template pages/`Forms`
   cleanup, stale test-project reference). See "Incomplete / pending", "Known issues" and
   "Recommended next task".
4. **Where should development continue?** **Next development stage: browser/UI end-to-end
   verification using the provisioned accounts/organizations/plans** — Account/workspace
   switching, Organization members/roles, Usage (basic/high/unserviceable), Documents
   upload/update/delete, and Chat streaming/document selection/sources across roles/workspaces
   (no automated data creation during verification; use the existing test environment carefully).
   Then optional Account security (change-password/logout-all) and UX polish. The optional Task 0.6
   SEO/cleanup work remains pending.

---

## Completed baseline (as of 2026-12-14)

> The baseline below describes the implementation at the end of Task 0.5. Task 1.0 was an
> assessment-only task; it did not change these components but recorded Backend contract changes
> that now block several data paths. See "Backend integration assessment (Task 1.0)".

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

## Backend integration assessment (Task 1.0 — 2026-12-18)

> **Type:** Assessment and roadmap only. No Frontend code, Backend code, database schema/SQL,
> generated API client or test files were created or modified.
>
> **Contract sources inspected:** the NSwag-generated client
> (`RagAssistant.Client/Generated/RagAssistantApiClient.cs`), the frontend authentication/documents/
> chat services and pages, the Backend tenancy middleware/attribute, `AccountController`,
> `DocumentsController`, `ChatController`, `TenantsController`, `WorkspaceLimitsController`,
> platform plan controllers, relevant Backend models/enums and Backend tenancy/progress
> documentation. The Backend project was **not** rescanned end-to-end.
>
> **Live Swagger status:** `https://localhost:7189/swagger/v1/swagger.json` was **unreachable**
> (connection failed) during this assessment. No live Swagger/generated-client diff was possible.
> The generated client was compared with the Backend controller attributes/DTOs and documentation.
>
> **Runtime status:** no live API call, database query, migration or build was performed for this
> assessment; all integration conclusions are static (code/contract inspection).

### Classification legend

| Label | Meaning |
|---|---|
| **Implemented and connected** | Frontend code calls the confirmed API contract; no missing prerequisite was found in code (live runtime not verified in Task 1.0). |
| **Implemented but partially connected** | UI/service wiring exists against the confirmed contract, but a prerequisite or sub-flow is missing (for example tenant context or a visibility UI). |
| **UI exists but API integration is missing** | Presentational UI exists without the required API call/wiring. |
| **Backend API exists but UI is missing** | Confirmed generated-client operation exists; no frontend page/service uses it. |
| **Backend capability/API is missing** | No endpoint/capability was found in the contract. |
| **Contract mismatch or requires investigation** | Generated client, Backend contract and Frontend call disagree, or the available contract is insufficient for a reliable UI decision. |

### 1. Backend capability-to-UI mapping

#### 1.1 Authentication and session

| Capability | Backend contract (confirmed) | Frontend status | Classification / notes |
|---|---|---|---|
| Login | `POST api/auth/login` (`LoginAsync`) | `AuthenticationService` + `/login` page | **Implemented and connected**; tenant-independent. |
| Registration | `POST api/auth/register` (`RegisterAsync`) returns `UserModel`, no tokens | `RegistrationService` + `/register` page | **Implemented and connected**; tenant-independent. |
| Token/session handling | Access + refresh token envelope; tenant-free JWT | `SessionTokenStore` (server memory + `ProtectedSessionStorage`), `RagAuthenticationStateProvider` | **Implemented and connected**; no localStorage tokens; single-flight refresh. |
| Refresh | `POST api/auth/refresh` (`RefreshAsync` via separate handler-free client) | `SessionTokenStore` + `RefreshTokenApi` | **Implemented and connected**; rotation persisted. |
| Logout | `POST api/auth/logout` (`LogoutAsync`) | `AuthenticationService.LogoutAsync`, `MainLayout` | **Implemented and connected**; best-effort revoke then local clear. |
| Logout all sessions | `POST api/auth/logout-all` (`LogoutAllAsync`) | `LogoutAllAsync` is unused | **Backend API exists but UI is missing**. |
| Change password | `POST api/auth/change-password` (`ChangePasswordAsync`, `ChangePasswordDto { currentPassword, newPassword }`) returns rotated tokens | `ChangePasswordAsync` is unused; no account/security page | **Backend API exists but UI is missing**. |
| Current-user information | No `/me` endpoint found; identity/roles/permissions are JWT claims (`AccessTokenReader`) | `AuthenticationUser.FromPrincipal`, Home page display | **Implemented and connected for JWT display**; **Backend API missing** for an authoritative profile endpoint. |
| Authentication error handling | 401/400/403/5xx envelopes; refresh on 401 | Localized mappings in auth/documents/chat services and streaming error mapping | **Implemented and connected** in code; live behavior unverified (Backend unreachable). |

#### 1.2 Multi-tenancy and workspace

| Capability | Backend contract (confirmed) | Frontend status | Classification / notes |
|---|---|---|---|
| Workspace discovery for the signed-in user | `GET api/account/workspaces` (`WorkspacesAsync`) — tenant-independent; returns active memberships/tenants only, excludes inactive roles and Demo workspaces; empty list when none | No caller; no workspace state | **Backend API exists but UI is missing**. |
| Current workspace read | `GET api/account/workspaces/current` (`CurrentAsync`) — **requires `X-Tenant-Id`** | No caller | **Backend API exists but UI is missing**. |
| Active tenant propagation | `X-Tenant-Id` header = tenant `PublicId` (GUID); validated per request | No tenant store, no header in `AuthenticationHeaderHandler`/`ChatStreamingClient` | **Backend capability exists; frontend missing** (critical blocker). |
| Tenant selection | Client-side choice validated by the header; no switch endpoint (by design) | Missing | **Backend API exists but UI is missing**; do not invent an endpoint. |
| Workspace types (`Personal`/`Organization`/`Demo`) | `UserWorkspaceModel` exposes `TenantPublicId`, `Name`, `TenantType`, `TenantStatus`, `MembershipStatus`, `IsOwner`, `IsPersonal`, `Roles` | Missing | **Backend API exists but UI is missing**. Personal is created on registration for normal users, but the UI must not assume a Personal workspace and must handle an empty list. |
| Tenant roles / membership reporting | `Roles` array + `IsOwner` in workspace models | Missing; Home only shows JWT global roles | **Backend API exists but UI is missing**. Role names are information, not authorization. |
| Effective tenant permissions | Backend `ITenantPermissionService` exists; **no endpoint exposes effective tenant permissions** | JWT claims carry only global `permission` values; tenant keys (`documents.manage`, `members.view`, `members.manage`) are deliberately never emitted as claims | **Backend capability/API missing** for a UI permission endpoint; **requires investigation** for role-based tenant UI gating. |
| Create Organization workspace | `POST api/tenants` (`TenantsAsync`, body `{ name }`) — tenant-independent; returns `UserWorkspaceModel` | No caller | **Backend API exists but UI is missing**. |
| Shared vs. dedicated tenant database behavior | Server-side routing; workspace models deliberately omit `DatabaseMode`/`DatabaseKey` | Not exposed | **No frontend integration required**; must not be surfaced. |
| User with no available workspace | Discovery returns an empty list; tenant-required routes return 400 without a selection | Missing | **Frontend handling missing**; must block tenant-scoped calls and offer logout/create organization. |
| Tenant switching and session implications | Selection changes the header only; JWT stays tenant-free; cached tenant data belongs to the previous workspace | Missing | **Frontend handling missing**; clear cached document/chat/source/query state on switch. |

#### 1.3 Documents

| Capability | Backend contract (confirmed) | Frontend status | Classification / notes |
|---|---|---|---|
| Document listing | `GET api/documents` (`DocumentsGETAsync`, query `search`, `page`, `pageSize` only) — `[RequireTenantContext]` | `DocumentService.GetDocumentsAsync` + `/documents` list | **Implemented but partially connected**: UI/service exist, but requests lack `X-Tenant-Id` (400) and visibility is not shown. |
| Document details | `GET api/documents/{id}` (`GetByIdAsync`) — tenant-scoped, foreign/private concealed as 404 | Details dialog calls `GetDocumentAsync` | **Implemented but partially connected** (tenant header missing); visibility not displayed. |
| Delete | `DELETE api/documents/{id}` (`DocumentsDELETEAsync`) — tenant-scoped | Confirmation dialog + `DocumentService.DeleteAsync` | **Implemented but partially connected** (tenant header missing). |
| Upload | `POST api/documents` multipart (`Type`, `FileName`, `CollectionName`, `SizeInBytes`, `Visibility`, `File`) — tenant-scoped | Upload dialog calls `DocumentService.UploadAsync` | **Contract mismatch or requires investigation** — see §4.1; currently broken before HTTP (null visibility/file) and the generated client cannot read the 200 success/failure envelope. |
| Update metadata / visibility | `PUT api/documents/{id}` (`UpdateDocumentRequest`, visibility nullable in Backend) — tenant-scoped | Edit dialog + `DocumentService.UpdateMetadataAsync` | **Contract mismatch or requires investigation** — generated DTO makes visibility non-nullable; service omits it, so default `0` is sent and rejected (400). No visibility UI. |
| Status and filtering | `DocumentDto.Status` values (`FileStatus` 0–6) are returned; list accepts only search/paging (no status/type/visibility filter) | Status labels/descriptions in list; no auto-refresh | **Implemented but partially connected**; **Backend API missing** for filters and status-change events/polling. |
| Private / Organization visibility | `DocumentVisibility` `1 = Private`, `2 = Organization`; upload defaults omitted visibility to Private; update `null` keeps existing; Organization visibility is effective only in Organization workspaces; backend `DocumentAccessScopeResolver` grants access to uploader and (for private) holders of `documents.manage` | No visibility field in upload/edit/list/details/chat picker | **Backend API exists but UI is missing** + upload/update **contract mismatch**. |
| Reindex / retry failed documents | No reindex/retry endpoint in the generated client or Backend controllers; `DocumentIndexingWorker` retries pending/failed states automatically (operator runbook only) | None | **Backend capability/API missing** (no client action; do not invent one). |
| Download / preview | No document content endpoint in the generated client/controllers | None | **Backend capability/API missing**. |
| Multi-tenant isolation | Backend filters documents/vectors by tenant + uploader/visibility; foreign ids return 404 | No tenant header; UI caches `_documentNames` per page | **Backend implemented; frontend tenant propagation missing**; clear caches on workspace switch. |

#### 1.4 Chat

| Capability | Backend contract (confirmed) | Frontend status | Classification / notes |
|---|---|---|---|
| Streaming chat (SSE) | `POST api/Chat/ChatStream` — `[RequireTenantContext]`, `chat.create`; accepts `conversationId`, `title`, `selectedDocumentIds[]`, `operation` | Custom `ChatStreamingClient` (preserved; generated `ChatStreamAsync` discards the stream) + `Chat.razor` | **Implemented but partially connected**: streaming code is intact and already sends the new query parameters, but lacks `X-Tenant-Id` (400 before streaming). Do not rewrite the streaming implementation. |
| Conversation list / history | `GET api/Chat/GetUserChats`, `GET api/Chat/GetChatDetails` — `[RequireTenantContext]`, `chat.read` | `ChatService` + sidebar/message views | **Implemented but partially connected** (tenant header missing). |
| Document selection (single/multiple) | `selectedDocumentIds` repeated query parameter (int[]); backend validates selected documents within the workspace | `ChatDocumentPicker` allows multiple selection; page maps to `SelectedDocumentIds` and sends them | **Implemented but partially connected**: picker calls `DocumentService.GetDocumentsAsync` (blocked by tenant header), shows status badges, has no visibility labels. |
| Private / Organization document visibility | Backend validates selected-document access by workspace/visibility/uploader; inaccessible ids are not usable | Picker uses tenant-scoped list; no explicit visibility display/filter | **Implemented but partially connected**; add visibility labels and rely on backend enforcement (do not assume access). |
| Source citations | `Sources` in `ChatDetailsDto` / stream completion; document id used to resolve file name via `DocumentService.GetDocumentAsync` | `ChatSources` + name resolution in `Chat.razor` | **Implemented but partially connected** (document-name lookup needs tenant header). |
| Operation selection | `operation`: `1 QuestionAnswering`, `2 Summarization`, `3 DocumentAnalysis`, `4 KeyPointsExtraction`; omitted = Auto. Backend routes `1/2`; `3/4` are routed correctly but return **501** (`ChatTurnStatus.Unavailable`) | Composer offers Auto + 4 operations; maps by numeric value; UI maps 501 to localized "unavailable" | **Implemented but partially connected** (tenant header missing); **Backend capability partial**: Analysis/KeyPoints APIs are present but not implemented yet. |
| Conversation delete / rename | No chat delete/rename endpoint in the generated client/controllers | None | **Backend capability/API missing**. |

#### 1.5 Plans, quotas and usage

| Capability | Backend contract (confirmed) | Frontend status | Classification / notes |
|---|---|---|---|
| Current plan / effective limits | `GET api/account/workspaces/current/limits` (`Limits2Async`) — **requires `X-Tenant-Id`**; returns `PlanCode`, `PlanName`, `Source`, `IsServiceable`, validity/period fields and `Limits[]` | No caller | **Backend API exists but UI is missing**. |
| Message limits | `PlanLimitDimension.MaxChatMessages = 5` in limits/usage dimensions | No UI | **Backend API exists but UI is missing**. |
| Document limits | `MaxDocuments = 1`, `MaxDocumentUploads = 6` | No UI | **Backend API exists but UI is missing**. |
| Storage / file-size limits | `MaxFileSizeBytes = 2`, `MaxTotalStorageBytes = 3`, `MaxMembers = 4` | No UI | **Backend API exists but UI is missing**. |
| Usage reporting | `GET api/account/workspaces/current/usage` (`UsageAsync`) — **requires `X-Tenant-Id`**; returns `TenantUsageModel` with per-rule dimensions (`used`, `limit`, `remaining`, periods, `ruleKey`, `isServiceable`, `source`) | No caller | **Backend API exists but UI is missing**. |
| Usage periods | `PlanLimitPeriodType` `1 Daily`, `2 CalendarMonth`, `3 SubscriptionCycle`, `4 DemoSession`, `5 Current`, `6 CustomInterval`; Backend calculates Persian/Jalali + `Asia/Tehran` boundaries | No UI | **Backend API exists but UI is missing**; usage period/date display missing. |
| Persian/Shamsi date display | Backend returns UTC timestamps and stores Persian-calendar boundaries; Persian UI dates must display as Jalali (backend review note; no shared frontend utility) | `DocumentFormat.Created` renders Gregorian `yyyy-MM-dd HH:mm`; no Jalali helper | **Frontend implementation missing**; planned for the usage/plan task and date display refinements. |
| Usage history | No history endpoint | None | **Backend capability/API missing**. |
| Subscription status / start in tenant limits | Backend review recorded a gap: tenant limits expose plan code/name/validity, **not subscription status/start** | None | **Contract gap / requires investigation**. |
| Organization-level plan configuration / overrides | Platform admin only: `PUT api/platform/tenants/{tenantPublicId}/subscription`, `PUT .../limits/overrides`, `GET .../limits`; requires global `plans.read`/`plans.manage` | No UI | **Backend API exists but UI is missing** (platform admin surface, not tenant self-service). |
| Plan catalog CRUD | `GET/PUT api/platform/plans[/{code}]`; global `plans.read`/`plans.manage` | No UI | **Backend API exists but UI is missing** (platform admin). |

#### 1.6 Organization management

| Capability | Backend contract (confirmed) | Frontend status | Classification / notes |
|---|---|---|---|
| Organization creation | `POST api/tenants` (`TenantsAsync`) — tenant-independent | None | **Backend API exists but UI is missing**. |
| Member listing | `GET api/tenants/current/members` (`MembersGETAsync`) — tenant context + tenant permission `members.view`; returns active/inactive members with `membershipId`, `userName`, status, `isOwner`, roles | None | **Backend API exists but UI is missing**. |
| Add member | `POST api/tenants/current/members` (`MembersPOSTAsync`) body `{ userId, roleIds }`; `members.manage`; adds an **existing active internal user id** only (default role when no ids; no invitation/user lookup) | None | **Backend API exists but UI is missing**; UX/contract gap: internal `userId` required, no lookup/invitation. |
| Replace member roles | `PUT api/tenants/current/members/{membershipId}/roles` (`RolesPUT2Async`) body `{ roleIds }`; full replace; tenant-role allowlist; `members.manage` | None | **Backend API exists but UI is missing**; role-id discovery is a gap (see below). |
| Remove member | `DELETE api/tenants/current/members/{membershipId}` (`MembersDELETEAsync`) sets status `Removed`; owning membership refused (409); `members.manage` | None | **Backend API exists but UI is missing**. |
| Invitations / registration from workspace | No invitation endpoint; explicitly out of scope on Backend (`TD-47`) | None | **Backend capability/API is missing**. |
| Organization settings (rename/archive/delete/suspend) | No endpoint found | None | **Backend capability/API is missing**. |
| Member paging/search | List is unpaged; no query parameters | None | **Backend capability/API missing** (backend `TD-44`). |
| Tenant role catalog for member role assignment | Roles are assigned by ids; `GET api/roles` requires **global** `roles.read`; there is no tenant-scoped role-catalog endpoint | None | **Contract gap / requires investigation** for a normal organization admin UI. |
| Roles & permissions management (global catalog) | `GET/POST/PUT/DELETE api/roles`, `POST api/roles/{id}/permissions[/remove]`, `GET api/permissions[/initialize]` require global `roles.*` / `permissions.*` | None | **Backend API exists but UI is missing** (platform admin; not tenant self-service). |
| User administration | `GET/POST/PUT/DELETE/activation/reset-password/roles api/users` require global `users.*` | None | **Backend API exists but UI is missing** (platform admin). |
| Role-based UI visibility | Tenant-only permissions are not in JWT; workspace list has role names only; no effective-tenant-permission endpoint | Frontend checks only JWT global `permission` claims (Documents page gating; `_permissionsKnown` falls back to visible when empty) | **Contract mismatch or requires investigation**; do not use role names/`IsOwner` as authorization. |

> **Platform-only APIs:** `api/platform/*`, `api/roles`, `api/permissions`, `api/users` are global
> administration operations (global permissions), not tenant-scoped workspace features. The
> generated client also exposes unauthenticated Backend debug `api/test/*` operations; the frontend
> must not use them. Their backend hardening is outside this frontend task.

### 2. Tenant/workspace integration assessment (critical)

1. **No tenant context exists in the frontend.** `AuthenticationHeaderHandler` attaches only
   `Authorization: Bearer …` and refreshes on 401; `ChatStreamingClient` shares that handler chain
   (normal and streaming `HttpClient`s both use it via `AuthenticationExtensions`) but neither adds
   `X-Tenant-Id`.
2. **Required endpoints fail without the header.** All `api/documents*` and `api/Chat*` routes,
   `api/account/workspaces/current`, `api/account/workspaces/current/limits`, `.../usage`, and
   `api/tenants/current/members*` are marked `[RequireTenantContext]`. The Backend middleware
   returns **400** when no selection is supplied, **400** for a malformed/conflicting selection, and
   **404** for an unavailable/foreign/unusable workspace. Therefore the existing Documents and Chat
   pages cannot load data today even though their services are wired.
3. **Tenant-independent endpoints:** `api/auth/*`, `api/account/workspaces` (discovery),
   `POST api/tenants` (create organization), `api/platform/*`, `api/roles`, `api/permissions`,
   `api/users` and `api/test/*` do not require a selection. A valid header is still resolved on
   tenant-independent routes, so a stale/invalid selection could turn them into 404s: attach the
   header **only** to tenant-scoped request paths (or only after validating the selection).
4. **JWT is not the active tenant.** Tokens carry no tenant claim; login/refresh stay tenant-free.
   The workspace list may be empty; do **not** synthesize or assume a Personal workspace. The
   Personal workspace is created at registration for normal accounts, but discovery and the UI must
   handle missing/inactive memberships gracefully (no-workspace state, logout, optional create
   organization).
5. **Selection and switching semantics:** selection is client state = workspace `TenantPublicId`
   from `GET api/account/workspaces`. Validate it with `GET api/account/workspaces/current` (or
   handle 404 by re-discovering). Switching is **not an API call**: update the active selection,
   clear workspace-scoped caches (documents, conversations, details, source-name map, limits/usage,
   members), then reload the current page. Keep selection circuit/tab-scoped (protected session
   storage or memory), not a shared `localStorage` value; clear it on logout and failed session
   renewal. There is no tenant-switch endpoint to invent.
6. **No `/me` endpoint:** current-user display remains JWT-based; workspace identity comes from
   the workspace models. Do not derive tenant context from JWT claims or from local storage.
7. **Shared vs. dedicated tenant behavior:** completely server-side; workspace models expose no
   database topology and the frontend must not request or display it.

### 3. Security and tenant-isolation review

- **Verified good:** tokens stay in server memory plus `ProtectedSessionStorage` (encrypted,
  tab-scoped); no token in `localStorage`; handler logs only status codes; UI permission checks are
  advisory while the API remains authoritative; 401 refresh is single-flight; 403/404 mappings
  exist in services; streaming cancellation is preserved.
- **Blocking gap:** no `X-Tenant-Id` propagation means tenant-scoped requests are rejected; once
  added, it must be present on both normal and streaming requests and preserved across a 401
  refresh replay (the handler clones request headers, so the tenant header must be part of the
  cloned request).
- **Cross-tenant cache risk:** `Chat.razor` keeps `_documentNames`/selected documents and
  `Documents.razor` keeps page state; these must be cleared/invalidated on workspace switch and
  logout. Never reuse a previous tenant's cached data.
- **Request gating:** services must fail fast when a tenant-scoped call is attempted without a
  selected workspace, instead of sending a request without the required context. The workspace
  discovery call itself is the exception (tenant-independent).
- **Role-based UI visibility:** tenant permissions (`documents.manage`, `members.view`,
  `members.manage`) are tenant-scoped and never emitted as JWT claims; `WorkspaceModel.Roles` holds
  role names only. There is **no effective-tenant-permission endpoint**, so the UI cannot reliably
  gate member management or `documents.manage` actions by actual permission today. Either show the
  action and surface 403 authoritatively, or defer those controls until the Backend provides an
  effective-permission contract. Never equate `IsOwner` or a role name with a permission.
- **Visibility handling:** show Private/Organization only as the backend-supplied value; never
  widen client assumptions; backend enforces uploader/visibility/`documents.manage` rules and
  conceals inaccessible documents as 404. Do not weaken Backend authorization to make UI flows work.
- **Auth replay limitation:** multipart uploads cannot be replayed after 401 (existing handler
  behavior); a pre-request proactive refresh already covers expiring tokens. Keep it documented.
- **Backend debug endpoints:** generated `api/test/*` calls are unauthenticated in the Backend
  (recorded as Backend R6); the frontend must not call or expose them.

### 4. Swagger / generated-client mismatches and API findings

> Live Swagger could not be fetched (`https://localhost:7189/swagger/v1/swagger.json`). The findings
> below are from comparing the generated client with Backend controller/DTO/attribute metadata and
> Backend documentation; re-check against Swagger when the Backend is running.

#### 4.1 Document upload (`DocumentsPOSTAsync`) — contract mismatch (High)

- Generated signature:
  `DocumentsPOSTAsync(FileType? type = null, string? fileName = null, string? collectionName = null, long? sizeInBytes = null, DocumentVisibility? visibility = null, FileParameter file = null, CancellationToken cancellationToken = default)`
  returning `Task` (no typed response body). Despite nullable defaults, the generated method throws
  `ArgumentNullException` for any `null` parameter, so `visibility` and `file` are effectively
  **required**.
- Backend `CreateDocumentRequest` declares `Visibility` and `File` as nullable and documents
  `null` visibility = `Private`; the controller validates and returns an anonymous
  `200 { IsSuccess, Message, Id }` (and returns **200 on application failure**, recorded as
  Backend review R7). The generated client therefore treats every 200 as success and discards the
  failure envelope; its declared 400/401 response type is `DocumentDtoApiResponse`, which does not
  match the controller's anonymous result shape.
- Frontend `DocumentService.UploadAsync` currently calls the method with
  `(upload.Type, upload.FileName, upload.CollectionName ?? string.Empty, upload.SizeInBytes, null, null, cancellationToken)`:
  it creates `file` but never passes it, passes `null` for `visibility` and `file`, and uses the
  method's `cancellationToken` instead of the service's `token`. The call throws
  `ArgumentNullException` before HTTP and is caught by the generic fallback ("unexpected").
- **Impact:** upload cannot work; even after passing real values, the frontend cannot distinguish
  an application failure from success because the generated method returns void/Task on 200.
  Resolving this requires a Backend contract decision (typed `ApiResponse`/4xx envelope) followed
  by NSwag regeneration, or an explicitly approved non-generated adapter; **never edit the
  generated file manually** and **never alter the generated signature locally**.

#### 4.2 Document update visibility (`UpdateDocumentRequest.Visibility`) — contract mismatch (High)

- Backend `UpdateDocumentRequest.Visibility` is `DocumentVisibility?` (null keeps the persisted
  value; value 0 is invalid and rejected by `DocumentValidator.ValidateVisibility`).
- Generated `UpdateDocumentRequest.Visibility` is a **non-nullable** `DocumentVisibility` defaulting
  to `0`. `DocumentService.UpdateMetadataAsync` neither accepts nor sets visibility, so the PUT
  serializes visibility `0` and the Backend rejects it with 400 validation failure.
- The frontend models/pages also lack visibility entirely (`DocumentDto.Visibility` exists in the
  generated DTO but is not displayed; upload/edit forms have no selector). Required fix: pass the
  current/explicit valid visibility (`1`/`2`) and add the selector; consider a Backend nullable-enum
  DTO/regeneration to match the intended contract.

#### 4.3 Other contract/client observations

- **Generated client is current enough to expose the new tenant features** (workspace, limits,
  usage, organization, plans, roles, permissions, users, test endpoints) — but almost all are
  unused by the frontend (only auth, document CRUD, chat list/details/streaming are referenced).
- **Unused generated methods (selected):** `WorkspacesAsync`, `CurrentAsync`, `Limits2Async`,
  `UsageAsync`, `TenantsAsync`, `MembersGETAsync`, `MembersPOSTAsync`, `RolesPUT2Async`,
  `MembersDELETEAsync`, `LogoutAllAsync`, `ChangePasswordAsync`, `PlansGETAsync`,
  `PlansGET2Async`, `PlansPUTAsync`, `LimitsAsync`, `SubscriptionAsync`, `OverridesAsync`,
  all `Roles*`/`Permissions*`/`Users*` administration methods, and the debug `api/test/*` methods.
- **Enums:** NSwag generated numeric enum members (`ChatOperation._1.._4`,
  `DocumentVisibility._1.._2`, `TenantType._1.._3`, `PlanLimitDimension._1.._6`,
  `PlanLimitPeriodType._1.._6`, `PlanLimitSource`, statuses). Frontend code maps chat operations
  numerically (`1..4`) and document types/statuses by number; new UI must map visibility
  (`1=Private`, `2=Organization`), workspace types/statuses, dimensions and periods explicitly
  (no name-based guesses).
- **Chat streaming:** generated `ChatStreamAsync` still discards the response body; the existing
  custom `ChatStreamingClient` is intentionally used (must be preserved) and already sends
  `selectedDocumentIds` repeated as query parameters and `operation` numeric value.
- **`GetChatDetailsAsync`:** generated `id` is nullable/optional while the Backend action requires
  an id; the frontend always passes a conversation id (minor contract looseness).
- **List/read operations require tenant context** in addition to permissions; there is no query
  parameter for visibility/status/type on `GET api/documents`.
- **Upload form fields:** generated client marks `collectionName` required despite backend treating
  it nullable/optional (`IsNullOrWhiteSpace` allowed); current code passes `string.Empty` which the
  backend accepts, but this is a generated-contract artifact to review during upload repair.
- **No effective-tenant-permission endpoint** (Backend R8) and **no subscription status/start in
  tenant limits** (Backend review gap) are confirmed contract gaps for planned UI.

### 5. Recommended implementation order (roadmap)

> Each task is intentionally small. Do not start tasks 1.4+ before Tasks 1.1–1.3 are complete.
> Keep Chat streaming (`ChatStreamingClient`, SSE parsing, cancellation) unchanged.

#### Task 1.1 — Authentication and session integration verification
- **Objective:** verify login, registration, token persistence, refresh rotation, logout, and error
  handling against the live tenant-independent Backend; document any contract drift.
- **Reuse:** `AuthenticationService`, `RegistrationService`, `SessionTokenStore`,
  `AuthenticationHeaderHandler`, `RefreshTokenApi`, `/login`, `/register`, `MainLayout`.
- **Required APIs:** `LoginAsync`, `RefreshAsync`, `RegisterAsync`, `LogoutAsync` (tenant-independent;
  do not attach `X-Tenant-Id`).
- **Dependencies:** reachable Backend with configured JWT settings; Backend registration/migrations
  applied by operator.
- **Files likely to change:** `Authentication/AuthenticationService.cs`,
  `Authentication/RegistrationService.cs`, `Components/Pages/Login.razor`,
  `Components/Pages/Register.razor` (only if verification finds drift); docs.
- **Risks / unresolved issues:** live Backend/Swagger currently unreachable; 401 vs 400/409 error
  shape mapping; token restore during circuit start; multipart 401 replay limitation.
- **Manual acceptance criteria:** sign-in succeeds and session survives reload; expired access token
  refreshes once and replays a GET/POST; logout revokes and clears local state; registration succeeds
  and routes to login; invalid credentials/inactive account/locked account show localized errors;
  no request to auth endpoints carries `X-Tenant-Id`; no token appears in browser storage/console.

#### Task 1.2 — Tenant context store and `X-Tenant-Id` propagation
- **Objective:** add a circuit-scoped workspace context (validated selection) and attach
  `X-Tenant-Id` to tenant-scoped requests only, on both normal and streaming HTTP chains.
- **Reuse:** `AuthenticationHeaderHandler`, `AuthenticationExtensions`/`CircuitHttpClient`,
  `ChatStreamingClient` shared handler, `SessionTokenStore` patterns.
- **Required APIs:** `GET api/account/workspaces` (`WorkspacesAsync`) and
  `GET api/account/workspaces/current` (`CurrentAsync`) for discovery/validation.
- **Dependencies:** Task 1.1; live Backend working with tenancy tables/migrations.
- **Files likely to change:** new `Tenancy/` service (context store + API service), new handler or
  extension of `AuthenticationHeaderHandler` (add header, preserve on 401 retry), `AuthenticationExtensions`,
  `Program.cs`, auth logout/session-clear integration, docs.
- **Risks / unresolved issues:** do not send the header to auth/workspace-discovery/platform/debug
  endpoints; header must survive refresh replay and streaming; clear selection on logout/failed
  refresh; 400 vs 404 semantics must map to user-visible workspace errors; no tenant claim in JWT.
- **Manual acceptance criteria:** with a selected workspace, document/chat/current/limits/usage
  requests carry the GUID `X-Tenant-Id` and succeed; without selection, tenant-scoped service calls
  fail locally with a workspace-required result and send no request; `/api/auth/*` and workspace
  discovery have no tenant header; 401 refresh replay retains the tenant header; streaming requests
  carry it too; logout clears selection.

#### Task 1.3 — Workspace discovery, selection, switcher and no-workspace state
- **Objective:** after login/session restore, load the user's workspaces, present a selector/switcher
  in the authenticated shell, validate the choice, handle empty/disabled workspaces, and clear
  data on switch. Optionally offer organization creation using the confirmed endpoint.
- **Reuse:** `MainLayout`, `NavMenu`, `PreferencesControls`, `LocalizationService`,
  `AuthenticationService`, `Routes`/`RedirectToLogin`, `/home`.
- **Required APIs:** `WorkspacesAsync`, `CurrentAsync`; optionally `TenantsAsync`
  (`CreateOrganizationRequest { name }`); no invented switch endpoint.
- **Dependencies:** Task 1.2.
- **Files likely to change:** new `Components/Layout/WorkspaceSwitcher.razor` (or equivalent), new
  workspace gate/selection component or page, `MainLayout.razor`, `NavMenu.razor`, `Home.razor`,
  `Program.cs`/DI, new localization keys (EN/FA), `SeoCatalog`/`robots.txt` only if a new route is
  added, docs.
- **Risks / unresolved issues:** empty list must not fabricate a Personal workspace; personal vs
  organization labels; stale selection 404 recovery; switching must clear chat/document/page caches;
  workspace selection must stay circuit/tab-scoped; no workspace topology display.
- **Manual acceptance criteria:** sign-in loads workspaces and selects a valid one (or shows a clear
  no-workspace state with logout/create-org); switcher lists Personal/Organization workspaces with
  roles/type; switching updates `X-Tenant-Id` and reloads data without re-login; a stale/deleted
  workspace returns to selection/refreshes discovery; no workspace → Documents/Chat do not fire
  tenant requests and explain why; create organization appears as a new workspace after discovery.

#### Task 1.4 — Documents list/details/delete integration and visibility display
- **Objective:** make existing Documents read/delete flows work with tenant context and display
  Private/Organization visibility; verify 400/403/404/409 mappings.
- **Reuse:** `Documents.razor`, `DocumentService`, `IDocumentService`, `DocumentFormat`,
  `DocumentUiText`, localization resources, details/edit/delete dialogs.
- **Required APIs:** `DocumentsGETAsync`, `GetByIdAsync`, `DocumentsDELETEAsync` (all tenant-scoped).
- **Dependencies:** Tasks 1.2–1.3.
- **Files likely to change:** `Documents/DocumentService.cs` (visibility mapping/errors),
  `Documents/DocumentFormat.cs` (visibility labels), `Components/Pages/Documents.razor` (list/details
  visibility column/field, workspace-aware error handling), localization resources, docs.
- **Risks / unresolved issues:** generated `DocumentVisibility` numeric mapping (`1/2`); backend
  migration for `doc.Document.Visibility` is an operator prerequisite (Backend review R1/outstanding
  migration); 404 conceals foreign/private documents; list has no visibility/status/type filters.
- **Manual acceptance criteria:** documents load for the selected workspace and reload on switch;
  search/pagination work; details show Private/Organization; delete asks confirmation and refreshes
  / shows 409/403 errors clearly; switching workspace clears list details; no request without
  tenant header; restricted/foreign id returns a not-found experience without leakage.

#### Task 1.5 — Document upload/update and visibility — resolve upload contract
- **Objective:** fix upload and metadata update using the intended contract with real visibility;
  resolve the upload success-envelope mismatch with the Backend owner before relying on it.
- **Reuse:** `Documents.razor` upload/edit dialogs (`EditDocumentModel`), `DocumentService`,
  `DocumentUpload`, `DocumentMetadataValidator`, `DocumentUploadLimits`, localization resources.
- **Required APIs:** `DocumentsPOSTAsync` (multipart: type, fileName, collectionName, sizeInBytes,
  visibility, file), `DocumentsPUTAsync` (`UpdateDocumentRequest` incl. visibility).
- **Dependencies:** Task 1.4; **Backend contract decision/change** for `POST api/documents`
  response shape (typed success/failure) and nullable visibility in generated DTO, then NSwag
  regeneration (never manual edits).
- **Files likely to change:** `Documents/DocumentService.cs`, `Documents/IDocumentService.cs`,
  `Documents/DocumentUpload.cs`, `Components/Pages/Documents.razor`, localization resources,
  potentially `RagAssistant.Client` only via regeneration after Backend changes.
- **Risks / unresolved issues:** current generated `DocumentsPOSTAsync` throws on nulls and returns
  `Task`; current service passes null visibility/file and ignores `file`; 200-on-failure cannot be
  detected; update sends visibility `0`; multipart 401 replay unsupported; upload quota failures
  return 409; backend `doc.Document.Visibility` migration prerequisite; do not use dummy/null values
  to make calls compile.
- **Manual acceptance criteria:** upload sends the selected file stream and visibility (Private
  default; Organization selectable in Organization workspaces), succeeds and shows the new document;
  failed validation/quota/plan errors surface from the real envelope; edit can change metadata and
  visibility without sending `0`; update/upload of foreign/private documents surfaces 404/403
  correctly; no manual edits to generated files.

#### Task 1.6 — Chat integration verification (streaming preserved)
- **Objective:** verify conversation list/history/streaming and selected-document/operation flows
  with tenant context; add visibility labels/filtering in the picker; keep the existing streaming
  implementation intact.
- **Reuse:** `Chat.razor`, `ChatSidebar`, `ChatMessage`, `ChatSources`, `ChatComposer`,
  `ChatDocumentPicker`, `ChatService`, `ChatStreamingClient`, `ChatOperations`, `ChatOperationText`,
  `ChatDocuments`.
- **Required APIs:** `GetUserChatsAsync`, `GetChatDetailsAsync`, SSE `ChatStream` with
  `conversationId`/`title`/`selectedDocumentIds[]`/`operation`; document lookups via `GetByIdAsync`.
- **Dependencies:** Tasks 1.2–1.3; Task 1.4 (and Task 1.5 for creating docs with visibility).
- **Files likely to change:** `Components/Pages/Chat/*` (visibility labels, picker UX, workspace
  reset, error mappings), `Chat/ChatDocuments.cs`, `Chat/ChatService.cs` (only if errors need
  mapping), localization resources, docs. **Do not rewrite SSE parsing/streaming.**
- **Risks / unresolved issues:** `DocumentAnalysis`/`KeyPointsExtraction` currently return 501 and
  must show the existing unavailable message; selected docs must be validated server-side; 400/404
  when workspace/doc is invalid; source-name resolution makes extra document calls; picker currently
  pages 20 documents with search and no visibility filter; chat delete/rename APIs do not exist.
- **Manual acceptance criteria:** conversations load, history pages earlier messages, streaming
  shows tokens and citations; multiple documents can be selected/removed/cleared and sent; document
  operations show selected docs and work for Q&A/Summarization; Analysis/KeyPoints show the
  unavailable message on 501; private/org visibility labels are visible and inaccessible documents
  are not usable; switching workspace clears chats/selection/source names; no request without tenant
  header; stop/cancel works.

#### Task 1.7 — Account/profile and security page
- **Objective:** add a signed-in account page showing identity/current workspace and providing
  change-password and logout-all-sessions; document that profile fields are JWT-derived.
- **Reuse:** `AuthenticationService`, `SessionTokenStore`, `AuthenticationUser`, `MainLayout` user
  menu, `PreferencesControls`/localization patterns, form/validation components.
- **Required APIs:** `ChangePasswordAsync` (`ChangePasswordDto { currentPassword, newPassword }`),
  `LogoutAllAsync`, optionally `WorkspacesAsync`/`CurrentAsync` for workspace summary; no `/me`
  endpoint exists.
- **Dependencies:** Tasks 1.1–1.3 (workspace display); no tenant header required for auth endpoints.
- **Files likely to change:** new `/account` page/component + CSS, `MainLayout` navigation/link,
  `Authentication/AuthenticationService.cs` (expose change-password/logout-all if not present),
  `Authentication/IAuthenticationService.cs`, localization resources, `SeoCatalog`/`robots.txt`
  (private route), docs.
- **Risks / unresolved issues:** password change returns rotated tokens (replace token set or
  force re-login); logout-all rotates security stamp and revokes sessions; password-policy errors;
  no profile-edit endpoint; email/username display only from JWT.
- **Manual acceptance criteria:** account page shows username/roles/permissions/current workspace
  from available contracts; change password validates confirmation and handles 400 policy errors;
  success updates tokens or cleanly re-authenticates without stale sessions; logout-all clears the
  local session and revokes other sessions; logout clears workspace selection; all texts localized
  EN/FA.

#### Task 1.8 — Organization management page (members; supported scope only)
- **Objective:** provide member listing, role replacement and removal for the current Organization
  workspace, plus clear handling of unsupported operations; do not invent invitations/settings.
- **Reuse:** `TenantsController` contract, new workspace context, `LocalizationService`, shared
  modal/table/form patterns from Documents, `Home` role badges (as display only).
- **Required APIs:** `MembersGETAsync` (`members.view`), `RolesPUT2Async` and `MembersDELETEAsync`
  (`members.manage`), optionally `MembersPOSTAsync` only if a usable user-id input is accepted;
  optionally `TenantsAsync` create org from Task 1.3; role lookup `RolesGETAsync` requires global
  `roles.read` (gap).
- **Dependencies:** Task 1.3; preferred after Backend provides effective tenant permissions and a
  tenant-scoped role catalog/user lookup (otherwise surface 403 and hide/disable unsupported actions).
- **Files likely to change:** new `/organization` page/components + CSS, workspace context/service
  calls, localization resources, `MainLayout`/`NavMenu` conditional link, `SeoCatalog`/`robots.txt`,
  docs.
- **Risks / unresolved issues:** tenant-only permissions not exposed to UI (no effective-permission
  endpoint, R8); adding members requires internal `Users.Id` and has no invitation/user search;
  role ids are not discoverable via tenant-scoped API; owner membership cannot be removed (409);
  no organization settings/rename/archive/delete, no member paging/suspend; private workspace must
  not show member management.
- **Manual acceptance criteria:** Organization workspace shows member list with status/roles/owner;
  non-Organization or non-permitted users receive a clear unavailable/403 experience (no data
  leak); role replace/remove call the confirmed endpoints and refresh; owner/self-removal guard
  shows the API conflict; no invitation or settings controls are shown because the contracts do
  not exist; Personal workspace never shows the page/entry.

#### Task 1.9 — Plan, quota and usage page with Persian/Jalali dates
- **Objective:** show current plan/effective limits and usage per dimension/period with serviceable
  state, plus a reusable Jalali date formatter for Persian UI.
- **Reuse:** `Limits2Async`/`UsageAsync` DTOs, `LocalizationService`, existing page/shell styling,
  `DocumentFormat` conventions.
- **Required APIs:** `Limits2Async` (`EffectiveLimitsModel`), `UsageAsync` (`TenantUsageModel`);
  both tenant-scoped.
- **Dependencies:** Tasks 1.2–1.3; date utility added in this task; Backend plan/usage migrations
  and plan rows configured by operator.
- **Files likely to change:** new `/plan` or `/usage` page/components + CSS, new Persian date helper
  (using `System.Globalization.PersianCalendar` and Tehran timezone semantics), optionally
  `DocumentFormat.Created` to use Jalali in Persian UI, localization resources, `NavMenu`,
  `SeoCatalog`/`robots.txt`, docs.
- **Risks / unresolved issues:** map numeric dimensions `1..6` and periods `1..6` explicitly;
  `isServiceable=false`/empty limits must be explained, not hidden; limits response lacks
  subscription status/start; usage history/billing absent; org overrides/plan assignment are
  platform-admin-only endpoints (do not mix into tenant page); dates are UTC—convert at display
  using Tehran/Persian calendar; Frontend culture switching must not break Gregorian/en display.
- **Manual acceptance criteria:** page loads plan name/code, serviceable state and each limit
  dimension (documents, file size, storage, members, chat messages, uploads) with correct units;
  usage shows used/limit/remaining and period/next-reset; Persian UI shows Jalali dates and
  English UI remains Gregorian/clear; unserviceable plan shows a clear message; switching workspace
  reloads limits/usage; no unsupported billing/override controls; 403/404 handled.

#### Task 1.10 — Remaining product workflows and UI refinements
- **Objective:** finish optional/remaining workflows only after the core sequence: platform-admin
  pages (plans, roles/permissions, users) if required by product priorities, document status
  refresh/polling (no reindex endpoint), optional account/workspace polish, legacy template cleanup,
  and optional Task 0.6 SEO configuration.
- **Reuse:** confirmed generated methods (`Plans*`, `Roles*`, `Permissions*`, `Users*`,
  `SubscriptionAsync`/`OverridesAsync`), service/error mapping patterns, `SeoCatalog`.
- **Required APIs:** only operations confirmed in the generated client and Backend controllers; no
  invented endpoints. All platform APIs require global permissions; all tenant APIs require the
  active workspace.
- **Dependencies:** Tasks 1.1–1.9; Backend contract decisions for upload envelope, tenant permission
  endpoint, subscription status, membership/user lookup, reindex if ever needed.
- **Files likely to change:** new admin pages/route entries if approved, status refresh in
  Documents/Chat, localization resources, SEO catalog/robots, docs; no Chat streaming rewrite.
- **Risks / unresolved issues:** scope creep; missing Backend capabilities (invitations, org
  settings, reindex, subscription status, usage history, effective tenant permissions); platform
  admin UI needs careful permission/authorization verification; do not expose `api/test/*` debug
  endpoints; do not create backend/database changes.
- **Manual acceptance criteria:** each added workflow maps to a confirmed endpoint and permission;
  platform routes are inaccessible to non-global-permission users with clear errors; no invented
  features; legacy cleanup does not remove required functionality; original Chat streaming and
  authentication behavior remain intact.

### 6. Risks and unresolved questions

1. **Live verification blocked:** Backend/Swagger at `https://localhost:7189` was unreachable; all
   API findings are static. The Backend docs also record unexecuted schema migrations, including
   missing migrations for `doc.Document.Visibility` and `chat.ChatConversations.TenantId`, mandatory
   multi-rule usage migration, and unseeded plans/usage data — operator prerequisites for runtime.
2. **Upload contract (High):** `POST api/documents` returns an anonymous 200 envelope (including
   200-on-failure) and generated `DocumentsPOSTAsync` returns `Task`; frontend cannot detect failure
   or use nullable visibility/file without a Backend contract decision/regeneration. Current
   `DocumentService.UploadAsync` passes null placeholders and is broken.
3. **Update visibility mismatch (High):** generated `UpdateDocumentRequest.Visibility` is a
   non-nullable enum defaulting to `0`, which the Backend rejects; no visibility UI exists yet.
4. **Tenant permission contract gap:** no endpoint exposes effective tenant permissions; JWT omits
   `documents.manage`, `members.view`, `members.manage`; workspace roles are informational only.
   Role-based UI visibility for organization management/private management cannot be exact yet.
5. **Workspace edge cases:** users with no active workspace/membership; Personal workspace must not
   be assumed; stale/invalid/foreign selection returns 404; selection must be cleared on logout and
   workspace switch must invalidate cached data.
6. **Header scope/retry:** attaching `X-Tenant-Id` to tenant-independent endpoints can cause 404
   if stale; must attach only to tenant-scoped paths; 401 replay must preserve the header; streaming
   shares the handler; no header on auth/workspace discovery.
7. **Organization UX gaps:** add member requires internal `userId` with no lookup/invitation;
   role ids require global `roles.read`; no members paging, suspend/resume, ownership transfer,
   organization rename/archive/delete, or audit trail; tenant permission seed/legacy owner-role
   prerequisite.
8. **Plan/usage gaps:** limits response lacks subscription status/start; no usage history/billing;
   organization overrides/plan assignment are platform-admin-only; plan/usage schemas/plan rows
   must be applied/seeded by operator; frontend lacks Jalali date formatting.
9. **Chat operations:** `DocumentAnalysis` (3) and `KeyPointsExtraction` (4) return 501; only Q&A
   and Summarization are implemented. UI must retain the unavailable mapping.
10. **`/me` absent:** profile is JWT-derived; no profile update endpoint; account page can only
    change password/logout-all and display claims/current workspace.
11. **Debug endpoints:** unauthenticated Backend `api/test/*` endpoints are present in the
    generated client (Backend R6); frontend must not call/expose them; backend hardening is out of
    scope.
12. **Existing project constraints:** stale test-project reference in `RagAssistant.Web.slnx`;
    no test project/files may be created or executed; legacy `/counter` and `/weather` remain.

---

## Tenant Context & Workspace Integration (Task 1.2 — 2026-12-18)

### Implemented
- **Tenant context (`Tenancy/`)**: scoped `TenantSelectionState`/`ITenantSelection` holds the active
  workspace `TenantPublicId` (GUID) and breaks the `IClient → handler → context → IClient`
  dependency cycle; scoped `ITenantContext`/`TenantContextService` owns the validated workspace list,
  status (`NotLoaded/Loading/Loaded/Failed`), localized error message, selection version, `Changed`
  and `ActiveWorkspaceChanged` events, `EnsureLoadedAsync`/`RefreshAsync`, validated `SelectAsync`,
  `ClearSelection` and session invalidation. `TenantContextService` subscribes to
  `ITokenStore.TokensChanged` and clears workspace state when tokens are cleared or the user
  identity changes; refresh rotation for the same user preserves the selection. No synchronous
  token-store calls are made from the event handler.
- **Workspace discovery/selection**: loads `GET api/account/workspaces` (tenant-independent) after
  layout authentication. Only valid non-empty GUID `TenantPublicId` entries are accepted. Existing
  selection is retained only if still present; otherwise a single verified workspace is
  auto-selected, multiple workspaces require explicit selection, and an empty list shows the
  no-workspace state. No Personal workspace is assumed and no switch endpoint is used.
- **Header propagation**: `AuthenticationHeaderHandler` classifies every request
  (`TenantRequestClassifier`) before token work:
  - **Tenant-independent** (36 Swagger operations): `api/auth/*`, `GET api/account/workspaces`,
    `POST api/tenants`, `api/platform/*`, `api/roles*`, `api/permissions*`, `api/users*`,
    `api/test/*`. Any `X-Tenant-Id` is removed; no tenant context is required.
  - **Tenant-required** (15 Swagger operations): `api/documents*`, `api/Chat*`,
    `api/account/workspaces/current*` (current, limits, usage), `api/tenants/current/members*`.
    Reads the current selection at request time, replaces any existing header with the GUID,
    and throws `TenantContextRequiredException` before sending when no valid selection exists.
  - **Unclassified** current Swagger operations: 0; unknown routes fail fast (no guessing).
  - Service mappings (`DocumentService`, `ChatService`) return the localized
    `Workspace.Msg.SelectionRequired` message for `TenantContextRequiredException`.
- **Normal/streaming clients**: unchanged shared `CircuitHttpClient` handler chain; the streaming
  SSE client (`ChatStreamingClient`) is untouched and receives the tenant header automatically;
  401 refresh replay clones request headers (including `X-Tenant-Id`) and the existing rejected-token
  single-flight fix remains intact.
- **Workspace UI**: `WorkspaceSwitcher` in the authenticated header (loading/error/empty/active
  states, replace-not-duplicate select, selection error); `WorkspaceStatePanel` for selection/loading/
  error/no-workspace; `MainLayout` loads workspaces after authentication and conditionally gates
  `/documents` and `/chat` when no workspace is selected while leaving Home/legacy pages, header
  navigation, preferences and logout accessible. All new text has EN/FA resource keys.
- **Cache isolation & stale responses**: Documents and Chat subscribe to
  `ITenantContext.ActiveWorkspaceChanged`, cancel in-flight list/stream/search work, clear page
  caches (documents, conversations, messages, selected conversation, document/source name map,
  selected documents), reset paging/errors/dialogs and reload under the new workspace. Selection
  versions + load versions discard responses initiated for another workspace; chat streaming
  cancellation/finally guards prevent an old turn from overwriting the new workspace; the chat
  document picker resets its document cache and closes its panel on workspace change. On logout or
  session invalidation the context clears the active workspace and all tenant state; pages clear
  via the workspace-change event.
- **No** database/SQL, Backend, generated-client or test changes. No extra tenant browser storage
  or URL parameters were introduced.

### Live verification (Backend reachable at `https://localhost:7189`)

Test account authenticated successfully; only one valid workspace existed:
`amin (Personal)`, public id `98714204-5f35-442f-aee7-f3b906a0c1f3`, type 1 (Personal), status 1,
owner true. No test organization or additional user was created (Section 4 was not needed).

| # | Check | Result | Evidence / notes |
|---|---|---|---|
| 1 | Login with supplied account | **Passed (live)** | `POST api/auth/login` → HTTP 200, `isSuccess=true`, access+refresh tokens present (not printed). In-app token storage/browser restore remains static only (no browser). |
| 2 | Workspace discovery | **Passed (live)** | `GET api/account/workspaces` without tenant header → HTTP 200, count 1, Personal workspace returned. |
| 3 | Workspace selection | **Passed (live contract + static UI)** | Selecting returned `PublicId`; `GET api/account/workspaces/current` with `X-Tenant-Id` → HTTP 200 matching public id. Browser click flow not live-executed. |
| 4 | Tenant-scoped request with correct header | **Passed (live)** | Documents list → HTTP 200 `isSuccess=true`; limits/usage → HTTP 200. |
| 5 | Tenant-independent request without header | **Passed (live + static)** | Login + workspace discovery succeeded without `X-Tenant-Id`; classifier strips header on independent paths (code inspection). |
| 6 | Missing tenant context blocked safely | **Passed (live + static)** | Backend: current/documents/chat without header → HTTP 400 "A workspace must be selected…". Frontend: handler throws `TenantContextRequiredException` before `SendAsync` (static) and UI gates `/documents`/`/chat`. |
| 7 | Document listing with selected workspace | **Passed (live)** | `GET api/documents?page=1&pageSize=5` with `X-Tenant-Id` → HTTP 200, `totalCount=0` (account has no documents; no documents created). |
| 8 | Chat conversation listing (safe tenant request) | **Passed (live)** | `GET api/Chat/GetUserChats?page=1&pageSize=5` with `X-Tenant-Id` → HTTP 200 with existing conversations; observed latency ~9.6 s (Backend performance note). Without header → HTTP 400 tenant error. |
| 9 | Streaming propagation | **Static only / endpoint acceptance live** | Handler chain shared; `POST api/Chat/ChatStream` with empty history and tenant header → HTTP 400 `Conversation history cannot be empty.` (tenant accepted); without header → HTTP 400 tenant-required. No chat turn/conversation created; actual SSE token stream not live-executed. |
| 10 | Workspace switching (multiple workspaces) | **Blocked** | Only one workspace available; no extra organization created (not needed per Section 4). Selection change/header replacement/cache reset verified by code inspection; single-workspace selection live-verified. |
| 11 | Tenant-specific cache invalidation | **Static only** | Implemented in Documents/Chat/Picker + version guards; no browser or second workspace available for live UI observation. |
| 12 | Logout clears selected workspace | **Passed (live API) / Static (frontend clear)** | `POST api/auth/logout` → HTTP 200; refresh after logout → HTTP 401 (revoked). `TokensChanged` reset of `TenantContextService` selection/state verified by code inspection; browser not used. |
| — | Foreign/unavailable workspace GUID | **Passed (live)** | `GET api/account/workspaces/current` with random GUID → HTTP 404 "The requested workspace is not available." (confirms GUID validation/server rejection; frontend also validates list membership). |
| — | Tenant-switch API | **N/A (correctly absent)** | No switch endpoint used or invented. |

### Limitations / notes
- Workspace selection is per-circuit/tab in memory; reload re-discovers and auto-selects only a
  single workspace, otherwise prompts selection. Selection is not persisted to browser storage/URL.
- Unclassified API routes fail closed; update `TenantRequestClassifier` when generated client routes
  change. Current Swagger has 0 unclassified operations.
- `GET api/account/workspaces/current/limits|usage` returned `isServiceable=false` with empty
  limits/dimensions (no plan/usage seed applied on this Backend); no plan page exists yet.
- Live Chat listing was slow (~9.6 s) but successful; no backend changes made.
- No live SSE turn was created; no test organization/additional user/documents/conversations were
  created. `api/tenants/current/members` on the Personal workspace returns 400 (Organization-only).
- Pre-existing document upload/update visibility contract defects remain (Task 1.4/1.5 scope).

---

## Document Management Integration (Task 1.3 — 2026-12-18)

### Actual API contract verified (live Swagger + Backend controller/DTO/validator)
- `GET api/documents`: query `search` (file name, max 256), `page` (1..1,000,000), `pageSize`
  (1..100; default 20); response `ApiResponse<DocumentDtoPagedResult>` (items, page, pageSize,
  totalCount, totalPages). No status/type/visibility filter, sorting or date filter parameters.
- `GET api/documents/{id}`: existing tenant-scoped document details; `404` for inaccessible/missing.
- `POST api/documents`: multipart fields `Type` (`FileType` 1 pdf, 2 doc/docx, 3 xls/xlsx, 4 txt,
  5 csv), `FileName` (required, validated extension/device-name rules), `CollectionName`
  (optional, `[A-Za-z0-9_-]+`, max 256), `SizeInBytes` (optional >0), `Visibility`
  (`DocumentVisibility` 1/2; omitted defaults to Private), `File` (required). Backend validates
  metadata/file then checks workspace plan limits (`MaxDocuments`, `MaxDocumentUploads`,
  `MaxFileSizeBytes`), returning **HTTP 200** with anonymous body `{isSuccess, message, id, errors}`
  (both success and application failure); 400/401/403/404/409/500 also possible. No 200 response
  schema is declared in Swagger.
- `PUT api/documents/{id}`: JSON `UpdateDocumentRequest` (`type`, `fileName`, `collectionName`,
  `sizeInBytes`, `visibility` nullable: omit to preserve, 1/2 valid; `0` rejected); returns
  `ApiResponse<DocumentDto>`; `404` when not writable; `400` validation; `403` permission.
- `DELETE api/documents/{id}`: returns `ApiResponse<bool>`; `404` missing/inaccessible; `409`
  referenced by chat sources; deletion marks pending deletion (backend cleanup worker).
- `DocumentDto`: `id`, `type`, `status` (`FileStatus` 0..6), `fileName`, `collectionName`,
  `sizeInBytes`, `visibility` (1/2), `creationDate`. Statuses: 1 Uploaded/waiting, 2 Indexed,
  3 Failed, 4 Processing, 5 Processed, 6 Deleting.
- File constraints: backend validator extension/name/collection rules; effective file-size limit
  comes from workspace plan (`MaxFileSizeBytes`; system maximum 100 MB, default plan 10 MB); the
  browser transport guard remains 100 MB. No reindex/retry or download/preview endpoint exists; no
  server-side filter/sort endpoints exist.

### Contract-mismatch decision (Task 1.0 items rechecked)
All four Task 1.0 mismatches were rechecked against the live Swagger/Backend and remain:
1. Generated `DocumentsPOSTAsync` still throws on null `visibility`/`file` despite Swagger/Backend
   treating those form fields as optional.
2. Generated upload method still returns `Task` while Backend returns the anonymous 200 envelope.
3. Generated method still requires `collectionName`; Backend treats it optional.
4. Generated `UpdateDocumentRequest.Visibility` is still a non-nullable enum (default 0); Swagger
   schema has no nullable ref; Backend validates nullable 1/2 and rejects 0.

**Resolution:** NSwag regeneration cannot safely fix these (no 200 response schema; no nullable
metadata in Swagger; regeneration would churn unrelated generated code and still return `Task`).
Therefore:
- **Upload-only adapter:** `IDocumentUploadApi`/`DocumentUploadApi` (`Documents/DocumentUploadApi.cs`)
  sends `POST api/documents` through the existing `CircuitHttpClient` pipeline (shared auth,
  refresh, tenant header) with exact multipart field names, omitted empty `collectionName`, valid
  `Visibility` (1/2), real `File` content/filename/content-type, and supports cancellation. It
  parses the confirmed anonymous 200 envelope (`isSuccess`, `message`, `id`, `errors`) and maps
  application failures/HTTP failures; no file names/content are logged. `DocumentService.UploadAsync`
  returns `DocumentResult<DocumentUploadReceipt>` (ID + backend message) and notifies the document
  catalog. Generated files were not modified; generated `DocumentsPOSTAsync` is unused.
- **Update:** uses existing generated `DocumentsPUTAsync` with an explicit valid visibility
  (`DocumentVisibilityInfo.Effective`: 1 or 2, never 0). When the user does not change visibility,
  the existing effective visibility is sent back unchanged, preserving persisted semantics.
- **Delete/List/Details:** retain generated client calls; shared HTTP status mapping now also
  carries server success messages (delete) and validation/conflict messages.
- **Backend change proposed (not applied):** to remove the adapter later, declare a typed
  200 response schema for upload (or return 4xx typed `ApiResponse` failures) and mark
  `Visibility` nullable in the OpenAPI update schema. No Backend/SQL changes were made.

### Visibility handling
- Verified numeric mapping: `Private = 1`, `Organization = 2`.
- Upload defaults to Private; Organization option is available only in an Organization workspace
  (disabled with an explanatory hint in Personal workspaces); validation rejects invalid/0 values
  before sending.
- List, details, edit and Chat picker display the actual returned visibility with badges/labels;
  edit preserves visibility unless changed (and only offers Organization in Organization
  workspaces). Backend remains the access-control authority; UI does not equate roles with access.
- `DocumentVisibilityInfo` centralizes label/description/CSS/effective mapping.

### Listing, details, search/filtering and pagination
- Listing loads tenant-scoped `GET api/documents` for the active workspace; displays name, type,
  size, status, visibility, creation date, collection, and actions; preserves loading skeleton,
  empty, error/retry, workspace invalidation and stale-response protections from Task 1.2.
- Details use `GetDocumentAsync` when the dialog opens and now include the visibility value and
  description.
- Search remains server-side (`search` by file name; placeholder/text updated accordingly);
  pagination unchanged (10/20/50/100; server `totalPages/totalCount`).
- Added client-side filters for status, type and visibility **over the currently loaded server
  page only** (server does not support these filters): reset to page 1 and reload server page 1
  when filters change, show “Showing X of Y on this page” plus server total, honest scope hint,
  clear-filters action, and a distinct filtered-empty state. No fake server-side filters.
- Old workspace requests and superseded loads are discarded via selection/load versions and
  cancellation; workspace switch resets search, filters, paging, dialogs and upload state.

### Upload, update, deletion, processing status
- Upload flow validates file presence, extension/type, browser guard 100 MB, collection rules and
  visibility; prevents duplicate submissions; supports cancellation (Cancel upload button + CTS,
  cancelled on workspace switch/dispose); shows indeterminate uploading state (no reliable HTTP
  percentage); displays real Backend message + document ID on success and explicitly says status
  appears in the list (does not claim indexing); refreshes page 1 and notifies Chat picker.
- Upload/update/delete operations are guarded by workspace selection version so old responses
  cannot overwrite the new workspace; busy flags/dialogs reset safely; catalog notifier fires on
  successful upload/update/delete.
- Update sends type/fileName/collectionName/sizeInBytes (preserved read-only fields) and valid
  visibility; success refreshes the list and shows localized notice.
- Delete keeps confirmation; displays backend success message when present; maps 403/404/409/5xx;
  refreshes list and decrements page if the last row disappears.
- Processing status uses Backend `FileStatus` values; uploaded documents are shown as Uploaded and
  not claimed as indexed. No reindex/retry endpoint exists (unsupported by current Backend; worker
  retries pending/failed automatically).

### Chat document picker integration
- `ChatDocumentPicker` now displays visibility label in document items and selected chips, keeps
  existing multi-select behavior and streaming protocol unchanged, and filters to eligible statuses
  (Indexed=2 / Processed=5 via `ChatDocuments.Retrievable`).
- Added scoped `IDocumentCatalogNotifier`/`DocumentCatalogNotifier`: successful upload/update/delete
  notifies; an open picker refreshes its list and discards stale catalog responses using a catalog
  version guard; closed picker reloads on next open. Workspace change still clears selected
  documents, caches and closes the picker; old workspace responses are discarded.
- Picker empty branch now offers Load More when more server pages exist (helps when a page has no
  eligible indexed docs); no SSE protocol changes.

### Live verification results (Backend reachable; account has 0 documents; Personal workspace)
| # | Check | Result | Evidence |
|---|---|---|---|
| 1 | Login | **Passed** | HTTP 200, `isSuccess=true` (tokens not printed). |
| 2 | Load documents with active tenant | **Passed** | `GET api/documents` with `X-Tenant-Id` → 200, `totalCount=0` (empty is successful, not failed). Without tenant header → 400. |
| 3 | Document details (existing) | **Blocked** | Account has no documents; no test doc created. Safe `GET api/documents/2147483647` → 404 `Document was not found.` (**Passed contract check**). |
| 4 | Tenant header propagation | **Passed** | List with header 200 vs without 400; existing Task 1.2 verification carries over. |
| 5 | Upload one small temporary document | **Blocked (Backend limits)** | Temp text file uploaded via exact multipart contract (`Type=4`, `FileName`, `SizeInBytes`, `Visibility=1`, `File`; collection omitted → accepted). Response HTTP 200 `{isSuccess:false, message:"The workspace document limits are unavailable; the upload was refused.", errors:null}`. No document created; temp file removed. |
| 6 | Verify actual upload response | **Passed (failure envelope) / Blocked (success)** | Confirmed HTTP 200 application-failure envelope shape parsed by adapter; success envelope not produced because limits unavailable. |
| 7 | Verify visibility values | **Static + contract Passed / Org live Blocked** | Swagger enum `[1,2]`, Backend `Private=1/Organization=2`; upload with `Visibility=1` passed request validation to limits gate; Organization workspace unavailable (only Personal; no extra org). |
| 8 | Update metadata | **Blocked (no doc) / Passed contract 404** | Safe `PUT api/documents/2147483647` → 404 `Document was not found.`; no existing document to update. |
| 9 | Delete created doc | **Blocked (no doc created)** | Upload refused before creation; safe `DELETE api/documents/2147483647` → 404 `Document was not found.`; no existing user data touched. |
| 10 | Chat picker loading | **Passed (empty list) / Static (eligibility)** | `GET api/documents?page=1&pageSize=20` returns 200 with 0 items (picker shows empty state); eligibility/visibility/refresh logic verified by code inspection. |
| 11 | Multiple document selection | **Blocked** | No eligible indexed documents exist; existing multi-select UI preserved/static. |
| 12 | Workspace switch clears document/picker state | **Static only** | Task 1.2 workspace isolation retained; no second workspace available. |
| — | Search | **Passed** | `GET api/documents?search=ragassistant-task13&page=1&pageSize=10` → 200, `totalCount=0`. |
| — | Test data created | **None** | No documents, users or organizations created; only a temporary local text file outside the repo was used and removed. |

### Limitations / notes
- Live upload success, real update and real delete remain blocked by missing workspace plan/limits
  seeding on the Backend (operator prerequisite; no SQL executed).
- No Organization visibility live test (Personal workspace only); UI disables Organization outside
  Organization workspaces.
- Filters are client-side current-page only; no server-side status/type/visibility filters,
  sorting, download/preview or reindex endpoints.
- Upload progress is indeterminate (no reliable byte-progress reporting in existing HTTP pipeline);
  cancellation and duplicate-submit protection are implemented.
- No backend debug endpoints used; no credentials/tokens in code, logs or docs; no browser tooling
  available (UI interaction verified statically).

---

## Account, Organization & Usage Management (Task 1.4 — 2026-12-18)

### Actual Backend API contracts verified (live Swagger + controllers/DTOs)
- Account/workspace: `GET api/account/workspaces` (tenant-independent, list of
  `UserWorkspaceModel`: TenantPublicId Guid, Name, TenantType 1 Personal/2 Organization/3 Demo,
  statuses, IsOwner, IsPersonal, Roles); `GET api/account/workspaces/current` (requires
  `X-Tenant-Id`); `POST api/tenants` (tenant-independent, body `{ name }`, 3–200 chars, no control
  chars, returns `UserWorkspaceModel`). No organization rename/archive/delete endpoint exists.
- Members: `GET api/tenants/current/members` (`members.view`, unpaged, returns
  `TenantMemberModel`: membershipId, userName, status 1 Active/2 Suspended/3 Removed, isOwner,
  roles string[], createdAtUtc, updatedAtUtc, deactivatedAtUtc); `POST` (`members.manage`, body
  `{ userId, roleIds? }`, existing internal user ID only; no invitation/email/user-search API);
  `PUT api/tenants/current/members/{membershipId}/roles` (replace roles; body `{ roleIds }`);
  `DELETE .../{membershipId}` (sets Removed; 404 if missing; owner removal guarded). Personal
  workspaces reject member management (400).
- Roles: `GET api/roles?Page=&PageSize=&IsSystem=&IsActive=` returns paged `RoleModel`
  (`id`, `name`, `description`, `isActive`, `isSystem`, `memberCount`, `permissionKeys` — observed
  empty in list output). Requires global `roles.read` (platform admin), so workspace managers get
  403. Active roles: `admin`, `Manager`, `organization_owner`, `user`. Tenant permission policy:
  tenant keys (`documents.manage`, `members.view`, `members.manage`) may only be granted to a
  platform tenant role (`organization_owner`); `POST api/roles/{id}/permissions` rejected custom
  role grant with HTTP 400 `Tenant permissions can only be granted to a platform tenant role.`
- Plans/usage: `GET api/account/workspaces/current/limits` (`EffectiveLimitsModel`: planCode,
  planName, source 0 Unavailable/1 Default/2 Plan/3 DemoPlan/4 TenantOverride, isServiceable,
  validUntilUtc, usagePeriodStartUtc/EndUtc, limits with dimension 1..6, value, systemMaximum,
  source, isClamped, ruleKey, periodType 1..6, periodStart/End, nextResetUtc);
  `GET .../usage` (`TenantUsageModel`: planCode/name, periodStart/End, isServiceable, dimensions
  with used/limit/remaining, isCumulative, isServiceable, source, period/rule fields).
- Administrative APIs verified and used for provisioning (as platform admin `amin`, global
  `plans.manage`/`roles.*`/`users.*`): `GET/PUT api/platform/plans/{code}` (SavePlanRequest name,
  description, isActive, isDemoPlan, sortOrder, rules[] dimension/periodType/value/interval),
  `PUT api/platform/tenants/{tenantPublicId}/subscription` (planCode, optional startsAtUtc/
  endsAtUtc), `GET/PUT .../limits/overrides`, `GET api/roles`, `POST/DELETE api/roles`,
  `POST api/roles/{id}/permissions`, `GET api/users`, `POST api/auth/register` (201, creates user +
  Personal workspace). `api/auth/register` is tenant-independent; all member/limits/usage calls
  require `X-Tenant-Id`.

### Implemented frontend
- **Services (`Account/`)**: `IAccountService`/`AccountService` (create organization with local
  validation 3–200/control chars + envelope/ApiException mapping); `IOrganizationService`/
  `OrganizationService` (members list, add existing user by ID with optional roles, replace roles,
  remove, assignable-role catalog filtering mirroring the Backend tenant-role policy; localized
  error mapping); `IPlanUsageService`/`PlanUsageService` (limits/usage); `AccountFormat`
  (dimension/period/source/member-status labels, byte/count formatting, Jalali calendar for `fa` /
  Gregorian for `en` using Asia/Tehran, explicit "Unavailable" for null); `WorkspaceRoles` helper
  (organization detection, roles lookup, manage-members heuristic based on `organization_owner`).
- **`/account` page**: signed-in identity (username, user ID, optional email, global roles,
  collapsible global permissions), active workspace card (name/type/owner-member/roles/public ID),
  available workspace list with switch buttons (reuses `ITenantContext.SelectAsync`; no parallel
  tenant mechanism), refresh, create-organization form (calls `POST api/tenants`, refreshes
  workspace context and selects the new organization), links to Organization/Usage. No rename/
  archive/delete controls (API absent).
- **`/organization` page**: active workspace summary; Personal-workspace explanation; non-manager
  permission-denied state with roles + backend-authoritative note; for organization workspaces with
  `organization_owner` role: member list (userName, membership ID, status, owner/role badges,
  joined date), add-existing-user form (numeric user ID, optional role checkboxes when catalog is
  accessible, default-role note, no fake invite), role editor when `GET api/roles` is accessible
  (disabled with explanation when 403), remove with inline alert-confirm dialog (owner/self
  protected), loading/error/retry/empty states, actual Backend messages, cancellation/version and
  workspace-switch cache isolation.
- **`/usage` page**: plan name/code/unavailability note, serviceable/not-serviceable badge, source,
  validity/usage period dates (only when returned), serviceability warning explanation, internal
  plan-management/no-payment note; 6-dimension limits/usage cards with used/limit/remaining, progress
  bar + ARIA only when both known and serviceable, exhausted badge vs unavailable badge/note,
  clamped system-maximum note, period/next-reset only from API values (no calculated reset);
  loading/error/partial-error/retry and workspace-switch invalidation.
- **Navigation/SEO**: NavMenu adds Account, Organization, Plan & Usage links with inline SVG icons
  and responsive tightening; `SeoCatalog` adds noindex private entries; `robots.txt` disallows new
  routes. Localization EN/FA parity 653 keys each; 168 keys used in new code all present.
- **No payment/checkout/billing UI, no speculative endpoints, no document/chat changes** (except
  navigation); Chat streaming untouched.

### Provisioned test environment (via supported APIs only; no SQL/DB/Backend changes)
- **New users** (registered via `POST api/auth/register`; strong unique passwords recorded only in
  the Task 1.4 final response, never in repository/docs/logs):
  - `ra_ui_owner_a` — user ID 4; intended role: **owner** of `RA-UI-Test-Org-A`
    (`organization_owner`, `IsOwner=true`); also Personal workspace owner.
  - `ra_ui_admin_a` — user ID 5; intended role: **non-owner workspace administrator** in
    `RA-UI-Test-Org-A` (`organization_owner` membership role, `IsOwner=false`; able to list/manage
    members) and **member** in `RA-UI-Test-Org-B` (`user` role); also Personal workspace owner.
  - `ra_ui_member_a` — user ID 6; intended role: **member** in `RA-UI-Test-Org-A` (`user` role)
    and **owner** of `RA-UI-Test-Org-B` (`organization_owner`, `IsOwner=true`); also Personal
    workspace owner.
  - Existing `amin` (user ID not recorded here) unchanged: only `amin (Personal)` workspace,
    `admin` global role, `isServiceable=false` (no free plan created).
- **Organizations created** via `POST api/tenants` by their dedicated owners:
  - `RA-UI-Test-Org-A` — public ID `92345d03-6e6e-4775-8070-150d5dc7ff86`; owner
    `ra_ui_owner_a`; members: `ra_ui_owner_a` (owner, `organization_owner`), `ra_ui_admin_a`
    (member, `organization_owner` role), `ra_ui_member_a` (member, `user` role).
  - `RA-UI-Test-Org-B` — public ID `593b941c-c23a-4462-9e75-aa0708e1a842`; owner
    `ra_ui_member_a`; members: `ra_ui_member_a` (owner, `organization_owner`), `ra_ui_admin_a`
    (member, `user` role) — different owner/member combination from Org A.
- **Plans created** via admin `PUT api/platform/plans/{code}`:
  - `ra-basic` — name `RA UI Test Basic`; active, non-demo; rules: MaxDocuments 10;
    MaxFileSizeBytes 5,242,880 (5 MB); MaxTotalStorageBytes 26,214,400 (25 MB); MaxMembers 5;
    MaxChatMessages 100 (SubscriptionCycle); MaxDocumentUploads 5 (SubscriptionCycle). Assigned to
    Org A via `PUT api/platform/tenants/{orgA}/subscription`.
  - `ra-high` — name `RA UI Test High`; active, non-demo; rules: MaxDocuments 1000;
    MaxFileSizeBytes 52,428,800 (50 MB); MaxTotalStorageBytes 536,870,912 (512 MB); MaxMembers 50;
    MaxChatMessages 20,000 (SubscriptionCycle); MaxDocumentUploads 500 (SubscriptionCycle).
    Assigned to Org B.
  - No `free` plan was created, leaving the existing `amin` Personal workspace as the
    unserviceable-limits scenario; no tenant overrides were applied.
- **Role provisioning finding**: created custom role `ra workspace admin` and attempted to grant
  tenant permissions, which the Backend rejected with HTTP 400
  `Tenant permissions can only be granted to a platform tenant role.` The admin test user was
  reassigned to the seeded non-owner `organization_owner` role in Org A (verified live members GET
  200 with `IsOwner=false`), and the unused custom role was deleted via `DELETE api/roles/{id}`.
  Final catalog: `admin`, `Manager`, `organization_owner`, `user`.
- **No test documents, conversations or additional organizations/users were created.**

### Live verification results
| Scenario / check | Result | Evidence |
|---|---|---|
| Existing `amin` one workspace + unserviceable limits | **Passed (live API) / Static UI** | `GET workspaces` → 1 (`amin (Personal)`, roles `admin`); `GET limits` 200 `isServiceable=false`, plan empty; `GET usage` 200 0 dimensions. |
| `ra_ui_owner_a` multiple workspaces / owner | **Passed (live API) / Static UI** | 2 workspaces (Personal + Org A owner `organization_owner`); Org A members list 200 with 3 active members; Org A limits/usage 200 `isServiceable=true`, plan `ra-basic`, 6 dims. |
| `ra_ui_admin_a` multiple workspaces / non-owner admin + member | **Passed (live API) / Static UI** | 3 workspaces; Org A `organization_owner` `IsOwner=false`, members GET 200 with 3 members; Org B `user` member, Org A/B current+limits+usage 200; role catalog GET 403. |
| `ra_ui_member_a` multiple workspaces / member + Org B owner | **Passed (live API) / Static UI** | 3 workspaces; Org A `user` member → members GET 403 (`You do not have permission...`); Org B owner `organization_owner` → members GET 200 (2 members); Org B limits/usage 200 `ra-high` 6 dims; Org A limits/usage 200 `ra-basic`. |
| Lower-limit plan (`ra-basic`) | **Passed (live API) / Static UI** | Org A limits exactly 10 docs / 5 MB file / 25 MB storage / 5 members / 100 chat messages / 5 uploads; usage serviceable 6 dims. |
| Higher-limit plan (`ra-high`) | **Passed (live API) / Static UI** | Org B limits 1000 / 50 MB / 512 MB / 50 members / 20,000 chat messages / 500 uploads; usage serviceable 6 dims. |
| Unserviceable workspace | **Passed (live API) / Static UI** | `amin (Personal)` limits `serviceable=false`, empty plan, usage 0 dims. |
| Tenant isolation / switching | **Passed (live API) / Static UI** | `owner_a` + Org B header → current/limits/usage 404; missing header → 400; `/api/account/workspaces` without header → 200; `admin_a`/`member_a` Org A/B headers return correct workspace names/plans/limits. |
| Member authorization (view) | **Passed (live)** | Org A: owner_a 200, admin_a 200, member_a 403. Org B: member_a 200, admin_a 403, owner_a (non-member) 404. |
| Member authorization (mutations) | **Passed (live API)** | member_a add to Org A → 403; member_a remove admin_a Org A → 403; member_a role update Org A → 403; owner_a delete missing membership → 404 `/The member was not found in this workspace.`; owner_a add/role-update during provisioning → 201/200. |
| Organization creation API | **Passed (live API) / Static UI** | Two organizations created via POST api/tenants during provisioning; response workspace PublicId/owner roles verified. |
| Registration API | **Passed (live API)** | Three accounts created via POST api/auth/register (201, active); credentials only in final report. |
| Role catalog access | **Passed (behavior) / UI role-change Blocked** | `amin` GET roles 200 (`admin`, `Manager`, `organization_owner`, `user`); owner_a/admin_a 403. Role-change UI controls disabled with explanation; full UI role editing not live-tested. |
| Custom tenant admin role with tenant permissions | **Failed / Blocked by Backend policy** | HTTP 400 `Tenant permissions can only be granted to a platform tenant role.`; not retried/worked around; role deleted. |
| Account/Organization/Usage UI browser interaction | **Static only** | Pages compile (0 warnings) and use live-verified APIs; no browser tooling available. |

### Limitations / Backend dependencies (not applied)
- No tenant-scoped assignable role catalog/effective tenant permissions endpoint; UI role changes
  disabled for workspace managers (403). Add-member without roles (default `user`) and removal work;
  role updates are supported only when role catalog is accessible.
- Only seeded `organization_owner` can receive tenant permissions; custom tenant admin roles cannot.
- No email invitation/user lookup: UI adds by numeric internal user ID only.
- Organization settings/rename/archive/delete, member paging/suspend, usage history, subscription
  status/start in tenant limits remain absent.
- Account security UI (change password/logout all) remains missing; no payment/plan-change UI by
  design.
- No browser verification; Jalali date formatting implemented for new Task 1.4 pages; existing
  documents dates remain Gregorian (not expanded).

---

## Chat Experience & Main Workflow (Task 1.5 — 2026-12-18)

### Initial assessment / existing architecture preserved
- Chat already used the generated client for conversation list (`GetUserChatsAsync`), details
  (`GetChatDetailsAsync`), document list/search (`DocumentsGETAsync`) and source document name
  lookup (`GetDocumentAsync`), plus the custom SSE `ChatStreamingClient` over the shared
  authenticated/tenant HTTP handler chain (preserving auth refresh, `X-Tenant-Id` and streaming
  without replacing it with generated `ChatStreamAsync`).
- Existing features retained: sidebar pagination/empty/error/retry, new chat, message loading/
  pagination, markdown rendering (headings/lists/code/blockquotes/tables/links, copy code),
  operation selector (Auto = omitted, Q&A=1, Summarization=2, Analysis=3, KeyPoints=4),
  document picker multi-select/search/eligibility (status 2/5)/visibility badges, source list,
  typing/streaming indicators, mobile sidebar and themes.

### Implemented fixes / completions
- **Composer input reliability:** `ChatComposer` now has an internal `_isSending` guard, clears
  the input immediately when a send starts (preventing drafts typed during streaming from being
  wiped when the request finishes), keeps the textarea usable for drafting, and disables send
  until the submission completes; Enter/Shift+Enter IME-safe handler preserved.
- **Conversation navigation while streaming:** selecting another conversation or starting a new
  chat now cancels the active stream (`CancelActiveStream`) instead of being blocked; it bumps a
  turn version and load version so the cancelled turn cannot overwrite the new conversation or
  append stale messages/errors/scroll state. Sidebar buttons remain usable during streaming.
  Workspace changes use the same cancellation/version path.
- **Stale-context isolation:** selecting a conversation clears selected documents; starting new
  chat clears them; catalog/document change notifications now clear stale selected documents in
  the picker; only eligible (`ChatDocuments.IsRetrievable`) snapshots are forwarded as
  `selectedDocumentIds`; workspace switch clears conversations/messages/source names/selected
  documents with stale-response guards (existing plus turn/load versions).
- **Failed/cancelled/empty turn correctness:** streamed user + assistant messages are both marked
  `IsPersisted=false` on cancellation, empty response or service/HTTP error, matching Backend
  behavior (turn persisted only after full completion) and preventing failed phantom messages
  from being resent in the next request history. Backend remains authoritative on reload.
- **Document scope transparency:** added `Chat.Picker.ScopeNote` explaining Q&A still searches the
  workspace knowledge base while selected documents are used by document operations such as
  Summarization; Analysis/KeyPoints unavailable note retained (501 mapped). Updated EmptyHint2 to
  avoid implying Q&A is restricted to selected documents.
- **Sources:** added `SourceNamesRevision` parameter through `ChatMessage`→`ChatSources` and
  updated `ChatMessage.ShouldRender` (also compares sources reference) so resolved document names
  re-render after async lookup; page bumps revision + notifies after resolution. Source display now
  distinguishes unknown (`DocumentId` null), unresolved fallback (`Document #id`), and failed lookup
  (`SourceUnavailable` with id); page/score remain shown only when returned. No names/pages/links
  are invented.
- **Conversation metadata/date:** sidebar conversation dates now use `AccountFormat.Date`
  (Jalali in Persian, Gregorian in English, Asia/Tehran). Sidebar toggle has localized show/hide
  aria labels. Markdown tables styled with bordered scrollable wrapper and readable header/cells;
  long answers/code blocks remain responsive/A11y.
- **Error/recovery:** existing localized error/retry states preserved; stream errors display in
  composer, leave input usable, and keep prior messages recoverable; conversation list/detail
  errors retry; no operation leaves UI stuck streaming.
- **Localization:** EN/FA parity increased to **656 keys each**; 3 new keys + 2 updated strings
  (`HideSidebarAria`, `SourceUnavailable`, `Picker.ScopeNote`, updated `EmptyHint2`).
- **No new endpoints/models/generated edits; no SSE protocol change; no Backend/SQL changes.**

### Backend contract/behavior confirmed (Swagger + ChatController/ChatOrchestrator)
- `GET api/Chat/GetUserChats?page=&pageSize=` (chat.read, newest activity first, paged
  `ChatConversationDto`: id/title/lastMessagePreview?/messageCount/createdAt/updatedAt — only
  returned fields displayed), `GET api/Chat/GetChatDetails?id=&page=&pageSize=` (chat.read, paged
  messages + sources per message: `documentId`, `chunkId`, `pageNumber`, `score`).
- `POST api/Chat/ChatStream` (chat.create, SSE): body conversation array; optional query
  `conversationId`, `title`, repeated `selectedDocumentIds`, numeric `operation`; events carry JSON
  string chunks, or `error`; 400/401/404/409/501 JSON envelopes before SSE. Backend
  routes Q&A to unchecked general RAG retrieval (selected IDs ignored for retrieval filtering),
  Summarization reads selected documents, Analysis/KeyPoints are routed then return 501; turns are
  persisted (user+assistant+sources) only after the complete answer stream finishes. No conversation
  rename/delete or message mutation endpoints exist.

### Live read-only verification (no conversations created)
| Check | Result | Evidence |
|---|---|---|
| `GetUserChats` (amin Personal) | **Passed (live)** | HTTP 200, 4 conversations, total 4, ~0.1 s. |
| `GetChatDetails` (existing conversation id 4) | **Passed (live)** | HTTP 200, title `سلام`, 4 messages, sources 0 (no invented sources). |
| `GetChatDetails` missing id | **Passed (live)** | HTTP 404 `Conversation was not found.` |
| Missing tenant header (`GetUserChats`/`ChatStream`) | **Passed (live)** | HTTP 400 workspace-required message. |
| `ChatStream` empty history with tenant | **Passed (live)** | HTTP 400 `Conversation history cannot be empty.` (no stream/data). |
| `GetUserChats` Org A (`ra_ui_owner_a`, plan `ra-basic`) | **Passed (live)** | HTTP 200, 0 conversations. |
| Cross-tenant Chat list (`amin` token + Org A header) | **Passed (live)** | HTTP 404 workspace not available. |
| Actual SSE token streaming / live source rendering | **Static only + Build verified** | No new turn/conversation created to avoid unnecessary persistent data; SSE client/pipe/cancellation/source resolution verified by inspection and build; backend endpoint validation/tenant behavior verified live. |

### Remaining limitations / Backend gaps
- No conversation rename/delete/message edit-delete APIs; no streaming source event (sources come
  from `GetChatDetails` after completion).
- Q&A does not support document-scoped retrieval restriction; only document operations use
  selected IDs. Analysis (3) and KeyPoints (4) still return 501.
- No browser-level verification performed; actual SSE streaming with plan-seeded test workspace
  and UI interactions remain for end-to-end review.
- Chat history context sent to the backend is limited to loaded messages (paged UI); very long
  conversations with unloaded earlier pages send only currently loaded persisted messages until
  “Show earlier messages” is used.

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
| Live API verification | **Reachable; selected live checks passed (Task 1.2)** | Backend+Swagger at `https://localhost:7189` reachable in Task 1.2. Live-verified: login 200; workspaces 200 (1 Personal workspace); current workspace with header 200; missing header 400; foreign GUID 404; documents list with/without header 200/400; chat list with header 200 (~9.6 s) and without 400; limits/usage 200 (`isServiceable=false`, no plan seeded); ChatStream empty-history with header 400 validation vs without header 400 tenant error; logout 200 and subsequent refresh 401. Browser UI/SSE token streaming not executed. |
| Authentication & session integration | **Verified statically + defects fixed (Task 1.1); login/logout live-verified (Task 1.2)** | Login 200 with tokens, logout revoke 200 and refresh-after-logout 401 verified live against Backend; token storage/ProtectedSessionStorage, in-app refresh rotation and browser flows remain static/unverified (no browser). |
| Tenant context / `X-Tenant-Id` propagation | **Implemented (Task 1.2)** | `ITenantContext`/`TenantContextService` + `TenantSelectionState`; selective classifier in `AuthenticationHeaderHandler` for both normal/streaming clients; fail-fast missing selection; header replaced not duplicated; removed on tenant-independent routes; unclassified API routes fail fast (0 unclassified Swagger routes). |
| Workspace discovery/selection/switcher | **Implemented (Task 1.2)** | `WorkspacesAsync` load/retry/error/empty states; auto-selects only when exactly one verified workspace, otherwise explicit selection panel; header `WorkspaceSwitcher`; route gate for `/documents` and `/chat`; no-workspace panel keeps logout accessible; selection validated against user list; circuit/tab-scoped memory only (no URL/localStorage). |
| Live workspace switching (multiple workspaces) | **Blocked** | Test account has only one valid workspace (`amin (Personal)`); no test organization/user was created (Section 4 only needed when no workspace). Switching path and header replacement verified by code inspection; single-workspace selection verified live. |
| Live SSE streaming | **Static only / endpoint header acceptance live** | Handler chain is shared (tenant header attached before send; replay copies headers); `ChatStream` empty-history request with tenant header returned validation error (not tenant error) and without header returned tenant-required 400; no conversation/turn was created live. |
| Documents management (listing/details/upload/update/delete/visibility/filters) | **Implemented (Task 1.3)** | Visibility display/selection (Private=1/Organization=2), upload-only HTTP adapter over shared handlers, valid visibility on update, upload cancellation, client-side current-page filters, processing status display, delete backend message, EN/FA parity (487 keys) |
| Upload success live verification | **Blocked** | Backend accepted the multipart upload request shape and returned HTTP 200 `isSuccess=false` (`The workspace document limits are unavailable; the upload was refused.`) because no plan/usage limits are seeded; no document was created. |
| Chat document picker integration | **Implemented (Task 1.3 + Task 1.5)** | Visibility shown in picker items/chips; only eligible statuses 2/5; catalog notifier refreshes picker after document upload/update/delete and now clears stale selections; scope note explains Q&A vs document operations; workspace/conversation switches clear selection; only retrievable IDs are sent |
| Chat conversation/message workflow | **Implemented (Task 1.5)** | List/details/existing selection/new chat; stream cancellation on conversation/new-chat/workspace switch with turn/load versions preventing stale overwrite; composer clears/guards input immediately and preserves drafts; failed/cancelled/empty turns marked unsaved; source names re-render reliably with unresolved/unavailable distinction; markdown table styling; Shamsi dates in sidebar; mobile sidebar aria label |
| Chat live streaming/citation verification | **Static only (SSE) / Live read-only API passed** | Live: `GetUserChats` 200 for `amin` (4 conversations) and Org A (0), `GetChatDetails` 200 for existing conversation (4 messages, 0 sources), 404 missing conversation, 400 missing tenant/empty history, cross-tenant 404. No new chat turn/conversation created; actual SSE token streaming/source rendering not live-executed (browser/LLM run not performed). |
| Account/Workspace UI | **Implemented (Task 1.4)** | `/account`: signed-in identity/global roles, active workspace, workspace list/switch, create organization form; live user/workspace/org creation APIs verified against Backend; browser interaction static only |
| Organization management UI | **Implemented (Task 1.4)** | `/organization`: active org summary, member list, add existing user by ID (default role when none), remove with confirmation, role edit when role catalog is accessible; 200/403 live authorization checks passed; no invitation/user-lookup/rename/archive/delete APIs |
| Plan/quota/usage UI | **Implemented (Task 1.4)** | `/usage`: plan/serviceability/source/validity/period, 6 dimensions with limits/usage/progress only when both known, exhausted vs unavailable states, Jalali dates in Persian; live basic/high/unserviceable responses verified; no payment/plan-change UI |
| Tenant-scoped role catalog for workspace managers | **Backend API missing/permission-gated** | `GET api/roles` requires global `roles.read`; org managers get 403. Role-change controls are disabled with explanation; add/remove/member list work |
| Custom tenant roles with tenant permissions | **Backend restriction** | Only seeded `organization_owner` can hold tenant permissions; POST role permissions returns 400 "Tenant permissions can only be granted to a platform tenant role." Custom role created for provisioning was removed; admin test user uses non-owner `organization_owner` role |
| Account security UI (change password/logout-all) | **Missing** | `ChangePasswordAsync` and `LogoutAllAsync` unused; Account page covers identity/workspaces only |
| `Forms/`, `DocumentForm/` | Present | Standalone HTML demos; decide whether to keep or remove |
| Pre-existing `DocumentService.cs` upload defect | **Resolved (Task 1.3)** | Null-placeholder `DocumentsPOSTAsync` call replaced with `IDocumentUploadApi` adapter; `CS8625` warning gone; build clean. |
| Effective tenant permission endpoint | **Backend API missing** | UI cannot gate `documents.manage`/`members.*` by actual permission; Organization UI uses the seeded `organization_owner` role heuristic matching the current Backend policy (only that role can hold tenant permissions) |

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
6. **No document download/preview, sorting, or server-side filter/reindex endpoints** in the API
   contract. *Task 1.3 clarification:* the UI renders the Backend `Status` (Uploaded/Processing/
   Indexed/Processed/Failed/Deleting), displays visibility, and applies client-side status/type/
   visibility filters only to the documents loaded on the current server page (server supports
   `search`, `page`, `pageSize` only; filters reset paging); reindex/retry and download/preview
   remain unsupported; failed/pending indexing is retried by the Backend worker only.
7. **Tenant context (Task 1.0 issue; resolved in Task 1.2).** All tenant-scoped requests now
   require a selected workspace and carry `X-Tenant-Id`; missing selection fails fast before HTTP.
   Live checks confirmed missing tenant returns 400 and foreign workspace 404 from the Backend.
8. **Document upload/update contract mismatch (Task 1.0; resolved in Task 1.3).** NSwag
   regeneration was not safe to fix the upload response/required fields or nullable update
   visibility (Swagger still has no 200 response schema and non-nullable visibility ref), so a
   small upload-only adapter (`DocumentUploadApi`) reuses the shared auth/tenant HTTP pipeline and
   parses the confirmed anonymous 200 envelope; update uses the generated PUT with an explicit
   valid visibility (1 or 2) preserving the existing value when unchanged. Generated files were not
   edited. See the Task 1.3 section and §5.6/§5.7 in `FRONTEND_ARCHITECTURE.md`.
9. **No effective tenant permission endpoint (Task 1.0).** Tenant-only permissions
   (`documents.manage`, `members.view`, `members.manage`) are not in JWT claims or workspace
   models, so role-based tenant UI gating cannot be exact yet.
10. **Missing Backend capabilities confirmed in Task 1.0:** invitations, organization settings
    (rename/archive/delete), user lookup, tenant role catalog endpoint, member paging/suspend,
    usage history, subscription status in tenant limits, document reindex, Chat Analysis/KeyPoints
    (501), `/me` profile endpoint.
11. **Authentication verification is static only (Task 1.1).** Swagger/Backend was unreachable, so
    no live login, invalid-credential, refresh-rotation, logout or registration smoke test was
    possible; no browser was used. Contract checks matched the generated client to Backend
    `AuthController`, auth DTOs and JWT claim constants; no authentication contract defect was
    found. The existing `authentication-architecture-assessment.md` §3.5 notes (login 204, logout
    failure 200) are stale relative to the current controller (login/refresh/logout rejections are
    401 envelopes; the client maps both 204 and 401 correctly).
12. **Refresh/session failure policy (existing design, Task 1.1 verified):** any refresh failure the
    refresh API reports as `null` (401/429, 5xx via `ApiException`, network error, or now timeout)
    clears the in-memory and persisted session and raises `TokensChanged`, so the user signs in
    again; HTTP 401 replay is attempted once for buffered bodies and not for multipart/streamed
    bodies. `RefreshAsync` raises `TokensChanged` while holding its refresh gate; subscribers
    (Task 1.2 tenant context) only perform synchronous in-memory resets and event notifications,
    never synchronous refresh/clear calls.
13. **Workspace selection is circuit/tab-scoped and memory-only (Task 1.2).** It is not stored in
    URLs or browser storage. On reload/session restore, workspaces are re-discovered; a single
    verified workspace is auto-selected, while multiple workspaces require explicit selection.
    Logout/session invalidation clears the selection and workspace state.
14. **Unclassified API routes fail closed (Task 1.2).** `TenantRequestClassifier` explicitly covers
    every current Swagger operation (36 tenant-independent, 15 tenant-required, 0 unclassified).
    Any future generated operation not classified throws before sending; update the classifier
    when the generated client/contract changes.
15. **Live performance observation (Task 1.2):** `GET api/Chat/GetUserChats` with the tenant header
    succeeded but took ~9.6 s in the live run (Backend/DB behavior, not a frontend issue). Limits
    and usage returned `isServiceable=false` with empty limits/dimensions because no plan/usage
    seed is configured; plan/usage UI (Task 1.9) must render this state gracefully.
16. **Live verification limits (Task 1.2):** no browser was used, so `ProtectedSessionStorage`
    restore, in-app refresh rotation, workspace switcher interaction, and actual SSE token
    streaming were not browser-verified. Multiple-workspace switching was not live-tested because
    the supplied account has only one valid workspace (no extra organization was created).
    `ChatStream` tenant-header acceptance was live-checked with an empty-history validation
    request (no data created); the shared handler covers streaming. Existing backend operator
    prerequisites (visibility/chat-tenant migrations, plan/usage scripts/seeding) remain.
17. **Document upload success blocked by Backend limits (Task 1.3):** the live multipart upload
    accepted the request shape/fields and returned HTTP 200 `isSuccess=false` with
    `The workspace document limits are unavailable; the upload was refused.` (workspace plan/limits
    not seeded). No document was created. Listing/search returned empty success, and details/update/
    delete returned safe 404 responses for a missing id. Upload success, real metadata update and
    delete require seeded workspace limits/documents (operator prerequisite; no SQL executed).
18. **Client-side document filters (Task 1.3):** status/type/visibility filters apply only to the
    loaded server page; server filtering supports `search` (file name), `page`, `pageSize` only.
    Filtering resets pagination to page 1 and reloads server search page 1; filtered count is shown
    as "on this page" alongside the server total. No fake server-side filter is implied.
19. **Document visibility (Task 1.3):** numeric mapping verified against Backend enum
    (`Private=1`, `Organization=2`); UI defaults to Private, shows visibility in list/details/chat
    picker, and preserves effective visibility on edit. Organization visibility is disabled in
    Personal workspaces (Backend normalizes to Private); live Organization-workspace behavior was
    not tested because only a Personal workspace was available (no extra org created).
20. **Upload UI/UX limits (Task 1.3):** upload shows an indeterminate busy state (the HTTP pipeline
    provides no reliable byte-progress events), supports cancellation via `CancellationToken`, and
    validates client-side extensions/browser guard (100 MB system maximum; effective Backend plan
    limits can be lower, e.g. default 10 MB). Upload success notice shows the Backend message and
    ID and explicitly states processing status appears in the list (never claims indexing).
    Reindex/retry is unsupported (no endpoint).
21. **Tenant role permission policy (Task 1.4):** tenant-scoped permissions (`documents.manage`,
    `members.view`, `members.manage`) can only be granted to the seeded platform tenant role
    `organization_owner`; custom roles cannot receive them (Backend returns 400). Therefore a
    non-owner workspace administrator is represented by an `organization_owner` membership role
    with `IsOwner=false`, and the Organization UI's manage/member-list visibility uses that role
    name (verified live: owner and non-owner with `organization_owner` get 200; `user` role gets
    403). The Backend remains authoritative; UI hides controls for non-management roles.
22. **Role catalog permission gap (Task 1.4):** `GET api/roles` requires global `roles.read`
    (platform admin), so workspace managers receive 403 and cannot discover assignable role IDs.
    The Organization UI therefore disables role selection/editing with a clear explanation while
    still supporting add-member without roles (Backend default `user` role) and member removal.
    `RoleModel.permissionKeys` also came back empty in the catalog list for all roles.
23. **Organization UX limitations (Task 1.4):** add-member accepts only an existing numeric internal
    user ID (no invitation/email or user-search API); there is no paging/suspend, no organization
    rename/archive/delete, and no organization settings endpoint. Owner membership roles and the
    current user's own membership are not editable/removable from the UI (owner protection/self
    safety; Backend remains authoritative). No fake invite/payment flows were added.
24. **Plan/usage UI behavior (Task 1.4):** displays real plan/limits/usage only; 0/missing limit is
    shown as unavailable, not unlimited or zero; progress appears only when both usage and limit
    are serviceable; exhausted is distinguished from unavailable; dates use Jalali calendar in
    Persian and Gregorian in English (Asia/Tehran) via `AccountFormat.Date`; no reset date is
    calculated, only Backend `nextResetUtc`/period fields are displayed. Plan changes are managed
    internally (no payment/checkout UI). `GET limits`/`usage` live responses verified for basic,
    high and unserviceable workspaces.
25. **Test environment created (Task 1.4):** see the Task 1.4 section for usernames/IDs,
    organization public IDs, plan codes and effective limit values. Credentials are **not** in
    documentation; only the task final response provides them. No extra documents/conversations
    were created.
26. **Chat document-selection semantics (Task 1.5):** Backend `selectedDocumentIds` are used for
    document operations (Summarization reads selected documents; Analysis/KeyPoints validate then
    return 501); for Question & Answer the backend routes to the general RAG pipeline and does
    **not** restrict retrieval to selected documents. UI wording/scope note and user guide state
    this explicitly; no document-scoped retrieval restriction is claimed.
27. **Chat persistence/cancellation behavior (Task 1.5):** Backend persists a turn only after the
    full answer completes successfully; cancelled/errored/empty turns are not saved and release
    the chat reservation. Frontend now marks both user and assistant messages of failed/
    cancelled/empty turns as not persisted so they are excluded from subsequent request history.
28. **Chat conversation gaps (Task 1.5):** Backend has no conversation rename/delete, message
    edit/delete, or streaming source event; sources are loaded from `GetChatDetails` after
    completion. Rename/delete are not offered. Source document names come from `GetDocumentAsync`;
    failed lookups show a localized "Source unavailable" label, and page/score are shown only when
    returned.
29. **Chat streaming live verification limit (Task 1.5):** read-only list/details/404/tenant/
    validation checks passed live; no new chat turn/conversation was created (avoiding unnecessary
    permanent data), so actual SSE token streaming and source rendering after a live turn remain
    for browser/end-to-end review. Streaming client, retry/refresh/tenant pipeline, cancellation and
    source resolution are build/static verified.
30. **Chat date/localization (Task 1.5):** conversation list dates use `AccountFormat.Date`
    (Jalali in Persian, Gregorian in English, Asia/Tehran); message clock times remain local
    `HH:mm`. Markdown tables now styled; code blocks remain LTR and copyable. EN/FA parity increased
    to 656 keys each.

---

## Pending manual configuration / verification

- Point `Api:BaseUrl` (`appsettings.json`) at a reachable Backend and ensure the Backend JWT secret
  is configured before attempting live login. The Backend/Swagger was reachable during Task 1.2
  and Task 1.3 (`https://localhost:7189`); keep it running for live checks.
- Task 1.4 created and assigned plans `ra-basic`/`ra-high` to `RA-UI-Test-Org-A`/`RA-UI-Test-Org-B`
  (both live `isServiceable=true` with 6 dimensions). Successful upload/update/delete can now be
  live-verified using those test organizations (no extra test document was created in Task 1.4);
  the existing `amin` Personal workspace remains intentionally unserviceable (no `free` plan
  created) to preserve that scenario.
- Remaining browser/manual checks when a browser is available: Account page with each provisioned
  user, organization member list/add/remove/role-control behavior, Usage rendering for basic/high/
  unserviceable plans, ProtectedSessionStorage restore, in-app reset/refresh with tenant header,
  workspace-switch cache isolation, settings/theme/language with the new pages, and SSE streaming.
  Live HTTP checks for the Task 1.4 APIs/roles/tenancy already passed; no browser was used.
- Backend operator prerequisites for runtime (do not execute SQL from frontend tasks): apply all
  required Backend migrations/scripts (tenancy core + membership permission seed, Task 4.1/4.2
  document/chat visibility & tenant columns, Task 5.1/5.2/5.2.1 plan/usage scripts), configure
  the Free/Demo/paid plans, and provision `usr.AppUsers`/Qdrant payload index as documented by the
  Backend operator guide.
- **Set `Seo:PublicBaseUrl`** in `appsettings.json` (or environment variable
  `Seo__PublicBaseUrl`) to the verified absolute production URL. Until then canonical URLs/`og:url`
  are omitted and `/sitemap.xml` returns 503. After configuring it, add the absolute `Sitemap:`
  line to `wwwroot/robots.txt` (currently commented placeholder).
- Decide the fate of the stale test-project reference in `RagAssistant.Web.slnx` (see above).
- Decide whether to keep or remove legacy template pages and the standalone `Forms/` /
  `DocumentForm/` folders.

---

## Recommended next task

**Next development stage: browser/UI end-to-end verification using the Task 1.4 test accounts,
organizations and plans** — sign in as `amin`, `ra_ui_owner_a`, `ra_ui_admin_a` and
`ra_ui_member_a`; exercise Account/workspace switching, Organization member list/add/remove and
role-control states, Usage for `ra-basic`/`ra-high`/unserviceable Personal, Documents
upload/update/delete (test plans now have upload limits), and the Task 1.5 Chat workflow
(streaming/cancel/conversation switch/document selection/source references). Then optional Account
security (change-password/logout-all) and remaining UI polish. See "Chat Experience & Main Workflow
(Task 1.5)", "Account, Organization & Usage Management (Task 1.4)" and "Backend integration
assessment (Task 1.0)" §5.

> Backend capabilities still needed for fuller UI/chat: conversation rename/delete, document-scoped
> Q&A retrieval, streaming source events, Chat Analysis/KeyPoints implementation, tenant-scoped
> assignable role catalog (or effective tenant permissions), email invitations/user lookup,
> organization settings, member paging/suspend, server-side document filters/reindex, usage history.

> Deferred/optional: **Task 0.6 — Production SEO Configuration & System UI Cleanup** (`Seo:PublicBaseUrl`,
> `robots.txt` `Sitemap:` line, `og:image`, `ReconnectModal` localization, legacy constant cleanup)
> and the bilingual Landing visual QA remain pending; they do not block the integration roadmap.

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

### Task 1.0 — Backend Integration Assessment & Frontend Implementation Roadmap
- **Date:** 2026-12-18
- **Type:** Assessment and documentation only (no Frontend/Backend code, database/SQL, generated
  client, generated-contract, or test changes; no broad implementation or page redesign).
- **Inspected:**
  - Required docs: `Docs/Ai/FRONTEND_RULES.md`, `FRONTEND_ARCHITECTURE.md`, `FRONTEND_PROGRESS.md`,
    `Docs/Guides/FRONTEND_USER_GUIDE.md`, `Docs/Changelog/FRONTEND_CHANGELOG.md`, and the existing
    `RagAssistant.Web/docs/*-assessment.md` files.
  - Frontend: `RagAssistant.Client` generated `IClient` interfaces/method signatures, `ChatStreamingClient`,
    `Authentication/*` (token store, handler, refresh, registration, claim projection),
    `Documents/*` (`DocumentService`, `DocumentUpload`, validators/format),
    `Chat/*` (`ChatService`, operations, permissions, documents), `Documents.razor`, `Chat/*`
    components/pages, `MainLayout`, `NavMenu`, `Home`, Login/Register, `Program.cs`,
    `AuthenticationExtensions`, configuration.
  - Backend contract (targeted, not full rescan): generated client compared with Backend
    `TenantResolutionMiddleware`, `RequireTenantContextAttribute`, `AccountController`,
    `DocumentsController`, `ChatController`, `TenantsController`, `WorkspaceLimitsController`,
    platform plan controllers, DTOs/enums, permission constants, and relevant Backend
    tenancy/implementation/usage/API-readiness documentation.
  - Swagger: `https://localhost:7189/swagger/v1/swagger.json` was attempted and was unreachable
    (connection failed); no live Swagger/generated-client diff was possible.
- **Key findings:**
  - **Tenant context is completely missing in the frontend.** Backend requires `X-Tenant-Id`
    (tenant `PublicId` GUID) on all documents/chat/current-workspace/limits/usage/member routes;
    missing/malformed selection → 400, unusable/foreign workspace → 404. `AuthenticationHeaderHandler`
    attaches bearer only and is shared by normal/streaming clients.
  - **Workspace APIs exist but are unused:** `WorkspacesAsync` tenant-independent discovery and
    `CurrentAsync` (requires header); no selection/switcher/no-workspace state; JWT is tenant-free;
    must not assume Personal workspace; no switching endpoint exists.
  - **Documents:** list/details/delete are wired but fail without tenant header; no visibility UI;
    upload is broken (`DocumentsPOSTAsync` generated method throws on null `visibility`/`file`,
    current service passes both null and ignores the created `file`; generated returns `Task` and
    cannot read the Backend's anonymous 200 success/failure envelope); metadata update sends
    visibility `0` because generated `UpdateDocumentRequest.Visibility` is non-nullable while the
    Backend expects nullable/1 or 2; no reindex/download/filter endpoints.
  - **Chat:** streaming custom client is preserved and already sends `selectedDocumentIds` and
    numeric `operation`; blocked only by missing tenant header (and picker visibility/tenant
    dependency). Q&A (1)/Summarization (2) implemented; Analysis (3)/KeyPoints (4) return 501.
  - **Plans/quota/usage:** `Limits2Async`/`UsageAsync` exist, no UI; dimensions 1–6/periods 1–6;
    Persian/Jalali date display utility missing; no usage history/billing; subscription status
    missing from limits response; org overrides/plan assignment are platform-admin-only.
  - **Organization:** create organization and member list/add/roles/remove APIs exist, no UI;
    add member requires internal `userId` (no invitation/user lookup), role ids require global
    `roles.read`, no org settings/rename/archive/delete, no paging/suspend; effective tenant
    permissions (`documents.manage`, `members.view`, `members.manage`) are not exposed by any
    endpoint and are never in JWT claims.
  - **Security review:** token custody/localStorage/logging reviewed (no token in localStorage or
    logs); tenant-scoped requests currently impossible; stale-header-on-tenant-independent-risk,
    clear-caches-on-switch, gating service calls, and 403/404 mapping documented; Backend debug
    `api/test/*` endpoints present in generated client must not be used.
  - **Swagger/generated-client mismatches documented in detail** (upload envelope/return type,
    update visibility nullability, required multipart fields, streaming response body, nullable
    chat id, numeric enums, unused new APIs).
- **Roadmap produced:** Tasks 1.1 authentication/session verification; 1.2 tenant context and
  `X-Tenant-Id`; 1.3 workspace discovery/selection/switcher/no-workspace; 1.4 documents
  list/details/delete/visibility; 1.5 document upload/update + contract resolution; 1.6 chat
  integration verification with streaming preserved; 1.7 account/profile & security; 1.8
  organization management (supported scope only); 1.9 plan/quota/usage + Jalali dates; 1.10
  remaining workflows/refinements — each with objective, reuse, APIs, dependencies, files, risks
  and manual acceptance criteria; risks/unresolved questions listed.
- **Files created:** none.
- **Files modified:** `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
  `Docs/Changelog/FRONTEND_CHANGELOG.md`.
- **Build/verification:** no source code changed; documentation-only task. No live API call or
  Swagger check succeeded (Backend unreachable); no SQL/database executed.
- **Testing:** No tests were written; no test project was created/recreated; no test files were
  added or modified; no tests were executed.

### Task 1.1 — Authentication & Session Integration Verification
- **Date:** 2026-12-18
- **Type:** Verification with targeted defect fixes; no architectural rewrite, no Backend/database/
  generated-client changes, no tests.
- **Reviewed:** `Authentication/*` (`AuthenticationService`, `RegistrationService`,
  `SessionTokenStore`, `ProtectedSessionTokenPersistence`, `RefreshTokenApi`,
  `AuthenticationHeaderHandler`, `RagAuthenticationStateProvider`, `AuthenticationExtensions`,
  `CircuitHttpClient`, `AccessTokenReader`, `TokenSet`, `ReturnUrlValidator`), Login/Register pages,
  `MainLayout` logout, `App.razor`/`Routes.razor` auth wiring, normal/streaming HttpClient
  registrations, generated auth methods/DTOs, and Backend `AuthController`, auth request/response
  DTOs, `ClaimConstants`, `JwtTokenService`.
- **Verified flows (static; Backend unreachable):**
  - **Login:** `POST api/auth/login` with generated `LoginRequest { username, password }`;
    success checks envelope `IsSuccess` and access token, stores `TokenSet`, projects JWT user,
    updates state via `TokensChanged`; invalid credentials maps 401 (and legacy 204) to invalid
    credentials; 400/403/429/5xx/network/timeout/cancel mapped; password cleared after submit;
    double-submit guarded; success navigates to sanitized local `returnUrl` (default `/home`).
  - **Registration:** `POST api/auth/register` with generated `RegisterUserRequest { userName,
    email, password }`; generated 201 envelope + value checked; 400/409/429/5xx mapped; **no
    tokens are issued** by the Backend and the page navigates to `login?registered=1` (preserving
    escaped `returnUrl`), requiring normal sign-in; validation uses DataAnnotations + localized
    messages; double-submit guarded.
  - **Token storage:** access + refresh tokens live only in scoped server memory and encrypted
    `ProtectedSessionStorage` (`RagAssistant.Web.Authentication.Tokens`); no token in
    `localStorage` (only non-sensitive `ragassistant.theme`/`ragassistant.lang`), cookies, URLs,
    logs or `ToString` (`TokenSet.ToString` masks tokens). Access expiry uses 60s skew; expired
    refresh tokens are cleared on restore; state provider treats expired refresh tokens as
    anonymous.
  - **Refresh:** dedicated handler-free named client (`ApiClientNames.Refresh`) via generated
    `RefreshAsync` avoids DI recursion; single-flight semaphore + double-check; rotation persists
    both tokens and raises `TokensChanged`; 401 triggers one forced refresh + one buffered-body
    replay (no duplicate `Authorization`; `Authorization` is replaced); failed refresh clears
    memory + persisted storage and returns anonymous state safely; multipart/streamed bodies are
    not replayed (documented limitation).
  - **Logout:** `POST api/auth/logout` with the refresh token on the auth-exempt path (no bearer),
    best-effort revoke, then always clears local tokens/persistence and raises state change;
    `MainLayout` navigates to `/login` with replace. Logout-all/change-password remain out of
    scope and unused.
  - **Identity claims:** Backend emits `UserId`, `preferred_username`, `useremail` (when present),
    `security_stamp`, `role`, `permission`; `AccessTokenReader` maps all identity/role/permission
    claims correctly from string or array shapes (display only; API authoritative).
- **Concrete defects fixed:**
  1. `AuthenticationHeaderHandler`: added `api/auth/register` to `AuthenticationPaths` so public
     registration never attaches a bearer token or triggers a proactive refresh.
  2. `AuthenticationHeaderHandler` + `ITokenStore`/`SessionTokenStore`: 401 replay now passes the
     rejected access token (`rejectedAccessToken`); if a concurrent request already rotated the
     pair, the newer non-expired token is reused instead of forcing another unnecessary refresh.
  3. `RefreshTokenApi`: added timeout handling (`TaskCanceledException` when caller did not cancel)
     returning `null` per `IRefreshTokenApi` contract, so the token store safely clears the session
     instead of letting an unhandled timeout escape the auth pipeline.
  4. `AuthenticationHeaderHandler.TryClone`: clears default content headers before copying original
     content headers, preventing duplicate/conflicting `Content-Type` on replayed String/Json content.
- **HTTP client readiness for Task 1.2:** normal and streaming `HttpClient`s share the same scoped
  `AuthenticationHeaderHandler` instance/handler chain; bearer attachment, proactive refresh and
  401 replay are identical for both; `TryClone` copies request headers (so a selectively attached
  `X-Tenant-Id` survives replay); refresh channel has no auth handler. No tenant header was added
  globally. Task 1.2 can extend the shared chain or handler selectively; `TokensChanged` is the
  session-change hook for clearing tenant state (subscribers must not synchronously call refresh/
  clear because the event can fire under the refresh gate).
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` succeeded (0 errors;
  1 pre-existing warning `CS8625` at `Documents/DocumentService.cs:94`, Task 1.5 scope).
- **Contract verification:** Swagger/Backend unreachable (`curl (7)` connection failed); no live
  auth smoke test or browser verification. No authentication contract defect found between the
  generated client and Backend controller/DTO/claim definitions. Existing
  `authentication-architecture-assessment.md` §3.5 notes about 204 login/logout-200 are stale
  versus the current controller (401 envelopes); the frontend maps both 204 and 401 correctly.
- **Remaining limitations:** live auth flows unverified; sessions per-tab; refresh failure
  (including timeout/network/429) signs the user out; refresh/state event under gate (documented
  for Task 1.2); multipart 401 replay unsupported; no `/me`; no account/security UI yet.
- **Files modified:** `Authentication/AuthenticationHeaderHandler.cs`, `Authentication/ITokenStore.cs`,
  `Authentication/SessionTokenStore.cs`, `Authentication/RefreshTokenApi.cs`; documentation files.
- **Files created:** none.
- **Documentation updated:** `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
  `Docs/Changelog/FRONTEND_CHANGELOG.md`. `Docs/Guides/FRONTEND_USER_GUIDE.md` not changed (no
  intentional user-visible authentication behavior change).
- **Tests:** No tests were written, modified or executed; no Test Project was created/recreated.

### Task 1.2 — Tenant Context, Workspace Selection & Live Backend Integration
- **Date:** 2026-12-18
- **Type:** Implementation + live integration verification (no Backend, database/SQL,
  generated-client changes; no tests).
- **Implemented:** scoped `ITenantContext`/`TenantContextService` + `TenantSelectionState`
  (`Tenancy/`); `WorkspacesAsync` discovery/validation and selection; selective
  `TenantRequestClassifier` + `X-Tenant-Id` propagation in `AuthenticationHeaderHandler` for
  normal and streaming clients; fail-fast missing-tenant exception mapped by Document/Chat
  services; header `WorkspaceSwitcher` and `WorkspaceStatePanel` with MainLayout route gate for
  `/documents` and `/chat`; Documents/Chat/ChatDocumentPicker workspace-change cache clearing,
  reload and stale-response/stream guards; EN/FA localization keys (33 new keys, parity).
- **Tenant classification:** 36 tenant-independent operations (auth, workspace discovery,
  create organization, platform/roles/permissions/users/test), 15 tenant-required
  (documents*, Chat*, current/current limits/usage, current members*), 0 unclassified Swagger
  operations; unknown routes fail closed. Full lists in the Task 1.2 section above.
- **Live results:** Backend+Swagger reachable; login 200; workspaces 200 (1 Personal workspace
  `amin (Personal)`, public id `98714204-5f35-442f-aee7-f3b906a0c1f3`); current with header 200;
  missing header 400; foreign GUID 404; documents with header 200 (empty); chat list with header
  200 (~9.6 s) and without 400; limits/usage 200 (`isServiceable=false`, empty); ChatStream empty
  history with header 400 validation vs without header 400 tenant error; logout 200 +
  refresh-after-logout 401. No test organization/user/documents/conversations created.
- **Not live-tested:** browser UI/ProtectedSessionStorage/in-app refresh rotation, actual SSE
  token streaming (no turn created), multiple-workspace switching and visual cache-isolation
  observation (only one workspace available; no extra org created). These are documented as
  Static only/Blocked in the verification table.
- **Files created:**
  - `RagAssistant.Web/Tenancy/TenantRequestClassifier.cs`
  - `RagAssistant.Web/Tenancy/TenantContextRequiredException.cs`
  - `RagAssistant.Web/Tenancy/ITenantSelection.cs`
  - `RagAssistant.Web/Tenancy/TenantSelectionState.cs`
  - `RagAssistant.Web/Tenancy/TenantContextStatus.cs`
  - `RagAssistant.Web/Tenancy/WorkspaceResult.cs`
  - `RagAssistant.Web/Tenancy/ITenantContext.cs`
  - `RagAssistant.Web/Tenancy/WorkspaceDisplay.cs`
  - `RagAssistant.Web/Tenancy/TenantContextService.cs`
  - `RagAssistant.Web/Tenancy/TenancyExtensions.cs`
  - `RagAssistant.Web/Components/Layout/WorkspaceSwitcher.razor` (+ `.razor.css`)
  - `RagAssistant.Web/Components/Layout/WorkspaceStatePanel.razor` (+ `.razor.css`)
- **Files modified:**
  - `RagAssistant.Web/Authentication/AuthenticationHeaderHandler.cs`
  - `RagAssistant.Web/Program.cs`
  - `RagAssistant.Web/Documents/DocumentService.cs`
  - `RagAssistant.Web/Chat/ChatService.cs`
  - `RagAssistant.Web/Components/_Imports.razor`
  - `RagAssistant.Web/Components/Layout/MainLayout.razor` (+ `.razor.css`)
  - `RagAssistant.Web/Components/Pages/Documents.razor`
  - `RagAssistant.Web/Components/Pages/Chat/Chat.razor`
  - `RagAssistant.Web/Components/Pages/Chat/ChatDocumentPicker.razor`
  - `RagAssistant.Web/Resources/SharedResources.resx` and `SharedResources.fa.resx`
  - Documentation: `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
    `Docs/Changelog/FRONTEND_CHANGELOG.md`, `Docs/Guides/FRONTEND_USER_GUIDE.md`
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` → **Build succeeded, 0 errors,
  1 warning** (pre-existing `CS8625` at `Documents/DocumentService.cs:95`, Task 1.5 scope).
- **Tests:** No tests were written, modified, deleted or executed; no Test Project was created or
  recreated; no testing frameworks/packages were added. Live HTTP checks were controlled manual
  integration checks only.

### Task 1.3 — Complete Document Management & Backend Integration
- **Date:** 2026-12-18
- **Type:** Feature implementation + controlled live integration (no Backend/database/SQL/
  generated-client changes; no automated tests).
- **Implemented:** visibility display/selection (`Private=1`, `Organization=2`; Organization
  disabled in Personal workspaces), upload-only adapter over shared auth/tenant HTTP pipeline
  (`DocumentUploadApi`), upload cancellation, real Backend message/ID notice, generated PUT with
  explicit valid visibility preserving current value, delete success message, client-side
  status/type/visibility filters over the loaded page (with explicit scope hint/count/empty state),
  details visibility, processing-status display, catalog notifier for Chat picker refresh,
  picker visibility labels + Load More in empty filtered page, 23 EN/FA resource keys (487 each).
- **Contracts decided/reported:** all four Task 1.0 mismatches remain in Swagger/generated client;
  NSwag regeneration not safe/effective (no upload 200 schema, non-nullable update visibility);
  adapter used for POST only; generated files untouched. Proposed Backend change documented but not
  applied (typed upload response/envelope and nullable update visibility schema).
- **Live results:** Swagger/Backend reachable; login 200; document list with tenant 200
  (`totalCount=0`), without tenant 400; search 200 empty; missing-id GET/PUT/DELETE each 404
  `Document was not found.`; upload multipart with exact fields reached Backend and returned HTTP
  200 `isSuccess=false` due to `The workspace document limits are unavailable; the upload was
  refused.` (blocked by unseeded plan/limits; no document created); temp local file removed;
  logout 200. No test data (documents/users/orgs) created. Update/delete on real documents and
  Organization visibility live checks blocked (no documents/org; no extra org created).
- **Files created:**
  - `RagAssistant.Web/Documents/DocumentUploadApi.cs`
  - `RagAssistant.Web/Documents/DocumentUploadReceipt.cs`
  - `RagAssistant.Web/Documents/DocumentVisibilityInfo.cs`
  - `RagAssistant.Web/Documents/DocumentCatalogNotifier.cs`
- **Files modified:**
  - `RagAssistant.Web/Documents/DocumentUpload.cs`
  - `RagAssistant.Web/Documents/DocumentResult.cs`
  - `RagAssistant.Web/Documents/DocumentService.cs`
  - `RagAssistant.Web/Documents/IDocumentService.cs`
  - `RagAssistant.Web/Program.cs`
  - `RagAssistant.Web/Components/Pages/Documents.razor` (+ `.razor.css`)
  - `RagAssistant.Web/Chat/ChatDocuments.cs`
  - `RagAssistant.Web/Components/Pages/Chat/ChatDocumentPicker.razor` (+ `.razor.css`)
  - `RagAssistant.Web/Resources/SharedResources.resx`, `SharedResources.fa.resx`
  - Documentation: `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
    `Docs/Changelog/FRONTEND_CHANGELOG.md`, `Docs/Guides/FRONTEND_USER_GUIDE.md`
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` → **Build succeeded, 0 errors,
  0 warnings** (the previous `DocumentService` CS8625 warning is resolved).
- **Tests:** No automated tests were written, modified, deleted or executed; no Test Project was
  created or recreated; no testing frameworks/packages were added. Live HTTP checks were controlled
  manual integration checks only.

### Task 1.4 — Account, Workspace, Organization & Usage Management
- **Date:** 2026-12-18
- **Type:** Feature implementation + multi-user/multi-organization test provisioning + live API
  verification (no Backend/database/SQL/generated-client changes; no automated tests; no browser).
- **Implemented:** `Account/` services (`AccountService`, `OrganizationService`, `PlanUsageService`,
  `AccountFormat`, `AccountResult`), `WorkspaceRoles` helper, `/account` page, `/organization`
  member-management page, `/usage` plan/limits/usage page, navigation links/icons, SEO noindex
  entries and robots disallows, EN/FA localization (653 keys each; 168 new/used keys verified
  present), Jalali/Gregorian date formatting with Asia/Tehran, unavailable-vs-exhausted quota
  handling, tenant-context reuse and workspace-switch invalidation/version guards.
- **Test environment provisioned (API only):** users `ra_ui_owner_a` (ID 4), `ra_ui_admin_a`
  (ID 5), `ra_ui_member_a` (ID 6); organizations `RA-UI-Test-Org-A`
  (`92345d03-6e6e-4775-8070-150d5dc7ff86`, plan `ra-basic`) and `RA-UI-Test-Org-B`
  (`593b941c-c23a-4462-9e75-aa0708e1a842`, plan `ra-high`); plans `ra-basic` (10 docs / 5 MB
  file / 25 MB storage / 5 members / 100 chat messages / 5 uploads) and `ra-high` (1000 / 50 MB /
  512 MB / 50 / 20,000 / 500); existing `amin` Personal left unserviceable. New-account passwords
  are intentionally not recorded in docs; see final report. Temporary custom role
  `ra workspace admin` was removed after Backend rejected tenant permissions grants.
- **Live verification:** workspaces for all four accounts, Org A/B tenant isolation and switching
  by header, plans/limits/usage (basic/high/unserviceable), member listing authorization
  (200/403/404), member mutation authorization (403/404), organization creation and user
  registration APIs, and role catalog access (amin 200; managers 403) all verified. UI-only
  behavior (rendering, dialogs, form interactions) remains static only (no browser).
- **Files created:**
  - `RagAssistant.Web/Account/AccountResult.cs`
  - `RagAssistant.Web/Account/AccountApiResults.cs`
  - `RagAssistant.Web/Account/IAccountService.cs`
  - `RagAssistant.Web/Account/AccountService.cs`
  - `RagAssistant.Web/Account/IOrganizationService.cs`
  - `RagAssistant.Web/Account/OrganizationService.cs`
  - `RagAssistant.Web/Account/IPlanUsageService.cs`
  - `RagAssistant.Web/Account/PlanUsageService.cs`
  - `RagAssistant.Web/Account/AccountFormat.cs`
  - `RagAssistant.Web/Tenancy/WorkspaceRoles.cs`
  - `RagAssistant.Web/Components/Pages/Account.razor` (+ `.razor.css`)
  - `RagAssistant.Web/Components/Pages/Organization.razor` (+ `.razor.css`)
  - `RagAssistant.Web/Components/Pages/Usage.razor` (+ `.razor.css`)
- **Files modified:**
  - `RagAssistant.Web/Program.cs`
  - `RagAssistant.Web/Components/_Imports.razor`
  - `RagAssistant.Web/Components/Layout/NavMenu.razor` (+ `.razor.css`)
  - `RagAssistant.Web/Seo/SeoCatalog.cs`
  - `RagAssistant.Web/wwwroot/robots.txt`
  - `RagAssistant.Web/Resources/SharedResources.resx`, `SharedResources.fa.resx`
  - Documentation: `Docs/Ai/FRONTEND_PROGRESS.md`, `Docs/Ai/FRONTEND_ARCHITECTURE.md`,
    `Docs/Changelog/FRONTEND_CHANGELOG.md`, `Docs/Guides/FRONTEND_USER_GUIDE.md`
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` → **Build succeeded, 0 errors,
  0 warnings**.
- **Tests:** No automated tests were written, modified, deleted or executed; no Test Project was
  created or recreated; no testing frameworks/packages were added. Live HTTP checks were controlled
  manual integration checks only. Credentials/tokens were never printed or saved to project files,
  documentation or logs.

### Task 1.5 — Complete Chat Experience & Main User Workflow
- **Date:** 2026-12-18
- **Type:** Feature completion + targeted fixes (no Backend/database/SQL/generated-client changes;
  no automated tests; no browser).
- **Preserved:** custom `ChatStreamingClient` SSE architecture and shared auth/refresh/tenant
  handler pipeline; existing conversation list/details/pagination, markdown renderer/code copy,
  document picker eligibility, operation selector, sources, themes/RTL/responsive layout.
- **Implemented/fixed:** composer immediate clear + `_isSending` double-submit guard (draft-safe);
  allow conversation/new-chat switching during streaming with cancellation and turn/load-version
  stale-response guards; clear selected documents on conversation/new-chat/workspace/catalog
  changes and filter forwarded IDs to retrievable documents; mark user+assistant messages not
  persisted on failed/cancelled/empty turns; source-name resolution revision to force ChatMessage/
  ChatSources re-render and distinct unresolved/unavailable source labels; localized
  show/hide-sidebar aria; conversation sidebar Jalali/Gregorian dates via `AccountFormat.Date`;
  markdown table styling; scope note clarifying Q&A vs document-operation selected-document
  semantics; 3 new keys + 2 updated strings (EN/FA parity 656 each).
- **API operations:** `GetUserChatsAsync`, `GetChatDetailsAsync`, custom SSE `ChatStream`
  (`conversationId`, `title`, repeated `selectedDocumentIds`, numeric `operation`), plus existing
  `DocumentsGETAsync` (picker) and `GetDocumentAsync` (source names). No new API signatures.
- **Live verification (read-only, no data created):** `GetUserChats` 200 for `amin` (4) and Org A
  (0); `GetChatDetails` 200 for existing conversation (4 messages, 0 sources); missing id 404;
  missing tenant 400; `ChatStream` empty history 400; cross-tenant list 404. Actual SSE streaming
  turn and live citation rendering not executed (no conversation created); static/build verified.
- **Files modified:** `Components/Pages/Chat/ChatComposer.razor`,
  `ChatSidebar.razor`, `Chat.razor`, `ChatMessage.razor`,
  `ChatMessage.razor.css`, `ChatSources.razor`, `ChatDocumentPicker.razor`,
  `Resources/SharedResources.resx`, `Resources/SharedResources.fa.resx`;
  docs (`FRONTEND_PROGRESS.md`, `FRONTEND_ARCHITECTURE.md`, `FRONTEND_CHANGELOG.md`,
  `FRONTEND_USER_GUIDE.md`). No files created.
- **Build:** `dotnet build RagAssistant.Web.csproj --no-incremental` → **Build succeeded, 0 errors,
  0 warnings**.
- **Tests:** No automated tests were written, modified, deleted or executed; no Test Project was
  created or recreated; no testing frameworks/packages added.

---

## Plans, Subscription, Purchase & Usage Integration (Task 1.8 — 2026-12-20)

### Status summary
- **Implemented:** `/plans` plan catalog/comparison/selection/confirmation/purchase workflow;
  `/usage` subscription dashboard + enhanced six-dimension quota UX; shared structured quota notice;
  `ISubscriptionService`/`SubscriptionNotifier`; quota propagation in account/document/chat results
  and streaming exceptions; tenant classifier updates; navigation/Account/SEO/robots updates; EN/FA
  localization (184 new keys each; 840 total parity).
- **Build Verified:** `dotnet build RagAssistant.Web.csproj --nologo -v minimal` → Build succeeded,
  0 warnings, 0 errors.
- **Static Verified:** resource key parity 840 EN / 840 FA and 0 missing keys used by code;
  `GET api/account/plans` tenant-independent; purchases/subscription tenant-required; generated client
  unchanged; no Backend/database/SQL/test files modified.
- **Live API Verified:** catalog, subscription, limits/usage, Free activation + purchase GET,
  structured quota error from upload, owner restriction 403, cross-tenant purchase lookup 404.
- **Pending / Blocked:** live Paid Mock Payment purchase (blocked by current Paid plan configuration:
  price=0, billing period unset, `isPurchasable=false` → HTTP 400 `This plan is not available for
  purchase.`); live Demo plan display/activation (no Demo plan in current catalog; Demo purchases are
  rejected by Backend); browser-level runtime UI interaction/rendering (static/build only).

### Actual API contracts integrated (live Swagger + generated client compared)
- `GET api/account/plans` — `PlansGETAsync`, tenant-independent; returns
  `PlanCatalogItemModelIReadOnlyListApiResponse` with `PlanCatalogItemModel` (code, name, description,
  planType 1 Free/2 Paid/3 Demo, sortOrder, priceAmount, currency, billingPeriodType,
  billingPeriodMonths, isPurchasable, isDefaultSelection, limits[], rules[] with ruleKey/dimension/
  periodType/value/intervalMonths/intervalDays). No Demo expiry/duration fields in contract.
- `GET api/account/workspaces/current/subscription` — `SubscriptionGETAsync`, tenant-scoped; returns
  `CurrentSubscriptionModel` (planCode, planName, planType, subscriptionState 0..7, subscriptionSource
  0..4, startsAtUtc, endsAtUtc, isServiceable, latestPurchasePublicId, latestPurchaseStatus).
- `POST api/account/purchases` — `PurchasesPOSTAsync`, tenant-scoped; body `CreatePurchaseRequest`
  (`planCode`, optional `idempotencyKey`); returns `PurchaseModel` (publicId, plan fields, price,
  currency, billing period/months, status 1 Pending/2 Succeeded/3 Failed/4 Cancelled/5 Expired,
  paymentProvider, isTestTransaction, createdAtUtc, completedAtUtc, subscriptionStartsAtUtc/EndsAtUtc,
  failureCode, failureMessage). Owner-only (non-owner 403); Demo rejected; Paid requires configured
  purchasable pricing; Free activates with provider `none`.
- `GET api/account/purchases/{id}` — `PurchasesGETAsync`, tenant-scoped; tenant-isolated (foreign
  purchase → 404).
- Existing `GET api/account/workspaces/current/limits` and `.../usage` unchanged; generated NSwag
  client already matched live Swagger; no regeneration/manual edits.
- Structured quota detail (`QuotaExceededDetail`): dimension string (e.g. `MaxFileSizeBytes`),
  currentUsage, limit, remaining, periodType string, periodStartUtc, periodEndUtc, nextResetUtc,
  isExhausted, recommendedAction (`WaitForReset`, `RenewPlan`, `Retry`, `ActivatePlan`). Present
  additively in failure envelopes including document upload 200 envelope and chat 409 envelope.

### Implemented behavior
- **Plan catalog/default selection:** all Backend plans rendered (cards + comparison table); no
  hardcoded price/quota; Free/Demo/Paid differentiated; Demo session info displayed when rule data
  exists with explicit note that catalog returns no fixed expiry; current plan highlighted by
  `PlanCode`; default preselection = first `IsDefaultSelection=true`, else Free, else purchasable Paid,
  else first plan; selection is UI-only and never auto-activates.
- **Purchase/activation:** confirmation dialog with focus/Escape; explicit provisional test/demo
  pricing and simulated Mock Payment notice for Paid; Free states no payment transaction; owner/Demo
  workspace gating; in-flight guard + stable idempotency key per confirmation; submits Backend request,
  refetches purchase via `GET purchases/{id}` when possible, interprets Pending/Succeeded/Failed/
  Cancelled/Expired distinctly; never shows success before Backend succeeds; failure panel shows
  failure code/message; pending has refresh status action; successful activation reloads catalog +
  subscription and notifies `SubscriptionNotifier` so `/usage` reloads.
- **Subscription dashboard (`/usage`):** plan name/code/type, subscription state (Unavailable/Free/
  Active/Pending/Suspended/Cancelled/Expired/Demo), serviceability from Backend, start date,
  expiration or no-expiration, billing period from matched catalog plan/latest purchase, source,
  latest purchase id/status and full latest-purchase details via `GET purchases/{id}`, state
  explanations for inactive/unserviceable states, action link to plans labeled view/upgrade/change/
  renew. Non-serviceable subscriptions never assumed to have paid access.
- **Six quota dimensions:** all six with used/limit/remaining, percentage, ARIA progress bar, source,
  period/start/end/next reset, clamped system maximum, multiple rule rows per dimension, zero/
  unavailable note (`0`/non-positive or unserviceable = unavailable, never unlimited), exhausted
  explanation with upgrade/renew link; no guessed values/resets; Jalali/Gregorian Asia/Tehran dates.
- **Quota error handling:** `QuotaExceededParser` parses raw envelope `quota`; result/exception types
  carry `QuotaExceededDetail`; shared `QuotaExceededNotice` displays localized dimension/used/limit/
  remaining/period/reset/recommended action/plans link inline where quota errors occur (Documents
  upload dialog, Organization add member, Chat stream notice) and on usage/subscription load errors;
  generic message suppressed when structured quota exists; non-quota errors unchanged.
- **Workspace isolation:** Planner/Usage subscribe to `ActiveWorkspaceChanged`, cancel CTS, increment
  load/selection versions, clear previous workspace state (catalog, subscription, latest purchase,
  limits, usage, errors, confirmation, purchase result) and discard stale responses; classifier
  updated (`GET api/account/plans` independent; `api/account/purchases*` required; current
  workspaces/subscription required); existing header propagation preserved.
- **Localization/theme/SEO:** all new UI uses resource keys (EN/FA), logical CSS + `--ra-*` tokens,
  responsive layouts; `/plans` added to `NavMenu`, Account card, `SeoCatalog` noindex/nofollow and
  `robots.txt` disallow.

### Live verification operations performed (2026-12-20)
- Registered `ra_ui_sub_test_20261220120229` (ID 7; Personal tenant
  `1b746845-3dd3-497f-8907-231a4be6aa26`), `ra_ui_member_test_20261220120229` (ID 8), and
  `ra_ui_quota_test_20261220120715`; created organization
  `RA-UI-Subscription-Test-Org-20261220120229` (tenant `1e7c0fb5-791e-4ceb-b03a-8d2952d79f5c`) and
  added member ID 8 with default `user` role. No existing data modified/deleted; no credentials/tokens
  stored in source or docs.
- **Reads:** `GET api/account/plans` (no tenant header) HTTP 200, 3 plans (`free`, `ra-high`,
  `ra-basic`); `GET subscription` HTTP 200 Free/serviceable; `GET limits` + `GET usage` HTTP 200 with
  all six dimensions (multi-rule rows for chat messages/uploads, periods and resets); `GET workspace`
  list HTTP 200.
- **Free flow:** `POST api/account/purchases {planCode:"free", idempotencyKey}` HTTP 200,
  `isSuccess=true`, purchase status 2 Succeeded, provider `none`, `isTestTransaction=false`;
  `GET purchases/{publicId}` HTTP 200 same record; subscription latestPurchaseId/status updated.
- **Paid flow:** skipped purchase because catalog `ra-high`/`ra-basic` have `priceAmount=0`,
  `billingPeriodType=0`, `billingPeriodMonths=null`, `isPurchasable=false`; attempt on `ra-high`
  returned HTTP 400 `The request is invalid.` / `["This plan is not available for purchase."]`.
  Mock Payment live purchase pending pricing configuration.
- **Demo flow:** no Demo plan in catalog; skipped live attempt. UI displays Demo metadata if present
  and never activates/purchases Demo plans.
- **Quota error:** multipart `POST api/documents` with 3 MiB PDF in Free workspace (limit 2 MiB)
  returned HTTP 200 `isSuccess=false`, message `The file exceeds the workspace file-size limit.`,
  `quota` = `{dimension:"MaxFileSizeBytes", currentUsage:3145728, limit:2097152, remaining:0,
  periodType:"Current", isExhausted:true, recommendedAction:"RenewPlan"}`.
- **Tenant isolation:** `GET api/account/purchases/{personalPurchaseId}` with organization tenant
  header returned HTTP 404 `The purchase was not found.`.
- **Owner restriction:** member workspace lookup showed org workspace `isOwner=false`; member
  `GET subscription` HTTP 200; member `POST api/account/purchases` HTTP 403 `Only the workspace owner
  can purchase or change the workspace subscription.`.
- **Not performed:** browser/UI runtime interaction or browser automation; live Paid success path and
  live Demo catalog display due to environment data gaps above.

### Backend issues / missing capabilities (recorded, not modified)
1. `GET api/account/plans` does not return explicit Demo duration/expiration timestamp fields; only
   rule period/interval data. UI shows available Demo session rules and states no fixed expiry is
   returned; add explicit demo expiry metadata to the catalog contract if required.
2. Paid plans `ra-basic`/`ra-high` lack pricing/billing/purchasable configuration, blocking live Paid
   Mock Payment purchase (HTTP 400 `This plan is not available for purchase.`). Configure via supported
   platform APIs to enable live verification.
3. No Demo plan is seeded in the live catalog; Demo purchase is rejected by Backend purchase workflow
   (confirmed from Backend contract/code; not modified) and no Demo workspace creation API exists in
   frontend scope.
4. No purchase-history endpoint; only `GET purchases/{id}` and latest-purchase fields in subscription
   are available, so UI fetches latest purchase by id.

### Files
- **Created:** `Account/QuotaExceededParser.cs`, `Account/ISubscriptionService.cs`,
  `Account/SubscriptionService.cs`, `Account/SubscriptionNotifier.cs`,
  `Components/Account/QuotaExceededNotice.razor` (+ `.razor.css`),
  `Components/Pages/Plans.razor` (+ `.razor.css`).
- **Modified:** `Account/AccountFormat.cs`, `AccountResult.cs`, `AccountApiResults.cs`,
  `AccountService.cs`, `OrganizationService.cs`, `PlanUsageService.cs`; `Documents/DocumentResult.cs`,
  `DocumentService.cs`, `DocumentUploadApi.cs`; `Chat/ChatResult.cs`, `ChatService.cs`,
  `ChatServiceException.cs`; `RagAssistant.Client/Streaming/ChatStreamingClient.cs`,
  `ChatStreamingException.cs`; `Tenancy/TenantRequestClassifier.cs`; `Program.cs`;
  `Components/_Imports.razor`; `Components/Layout/NavMenu.razor`; `Components/Pages/Account.razor`,
  `Usage.razor` (+ `.razor.css`), `Documents.razor`, `Organization.razor`,
  `Chat/Chat.razor` (+ `.razor.css`); `Seo/SeoCatalog.cs`; `wwwroot/robots.txt`;
  `Resources/SharedResources.resx`, `SharedResources.fa.resx`; docs (`FRONTEND_RULES.md`,
  `FRONTEND_ARCHITECTURE.md`, `FRONTEND_PROGRESS.md`, `FRONTEND_USER_GUIDE.md`,
  `FRONTEND_CHANGELOG.md`).
- **Not modified:** Backend source, database schema, SQL scripts, generated NSwag files, test
  projects/files.

### Recommended next task
Configure a purchasable Paid plan with provisional test pricing/billing period (and optionally seed a
Demo plan) through supported platform APIs, then verify the live Paid Mock Payment purchase flow and
Demo display in a browser; also perform browser-level verification of the `/plans` confirmation/
result dialogs, `/usage` subscription/quota dashboard, workspace switching and structured quota
notices. Existing pending items (Account security UI, ReconnectModal translation, production SEO
configuration, legacy template cleanup) remain.

---

## Anonymous Demo Guest Integration (Task 1.11 — 2026-12-20)

### Status summary
Implemented the complete anonymous guest Demo workflow against the running Task 1.10 Backend:
live availability, explicit Demo activation, protected guest credential storage, guest Chat and
Documents access, guest-only navigation/actions, Demo status/expiration UX, recovery redirects,
`/plans` and Landing discovery, EN/FA localization, SEO/robots registration, and documentation.
Authenticated login/session, workspace selection, Free/Paid plan purchase behavior and the custom
streaming client are preserved. No Backend source, database scripts, test projects or test files
were created, modified or executed.

### NSwag regeneration and API contract
- Regenerated the generated client with the existing workflow:
  `dotnet msbuild RagAssistant.Client.csproj -t:GenerateApiClient` (Backend live Swagger at
  `https://localhost:7189/swagger/v1/swagger.json`, generation succeeded).
- Generated additions include `AvailabilityAsync`, `SessionsAsync`, `Current2Async` and optional
  `x_Demo_Token` parameters on the demo-enabled generated operations; `RagAssistant.Client` is
  generated output only (no manual edits).
- Updated existing service call sites (`DocumentService`, `ChatService`, `PlanUsageService`,
  `SubscriptionService`) to use `cancellationToken:` named arguments so existing cancellation
  tokens are not passed as `x_Demo_Token` values.

### Implemented Demo architecture
- **New `Demo/` services (circuit-scoped):**
  - `DemoSessionPersistence` — dedicated `ProtectedSessionStorage` key
    `RagAssistant.Web.DemoSession` (no `localStorage`, no URLs/logs/UI exposure).
  - `DemoSessionState` — in-memory token/metadata/end-reason/session-version state with
    `Changed`, `SessionChanged`, `SessionEnded`; clears on auth token changes and refuses to
    restore alongside JWT credentials.
  - `DemoSessionService` — availability, start (in-flight guard), current status, local end;
    maps 200/400/401/403/404/409/429/5xx/network/timeout/cancellation and typed backend envelope
    messages into localized `DemoResult<T>` values.
  - `DemoRequestClassifier` — exact generated demo-token route allowlist; `TenantRequestClassifier`
    classifies `api/demo/*` as tenant-independent.
- **HTTP/streaming:** `AuthenticationHeaderHandler` attaches `X-Demo-Token` only for allowed
  demo routes when no JWT exists, removes `Authorization`/`X-Tenant-Id` on Demo requests, removes
  `X-Demo-Token` on non-Demo requests, and clears Demo state on any Demo 401 (including streaming).
  Bearer refresh/replay for authenticated requests is untouched; custom `ChatStreamingClient` and
  SSE handling remain unchanged.
- **Guest UI/routing:** `MainLayout` restores/validates Demo state, exposes guest header actions
  (Demo status/remaining time, Login, Register, Exit Demo), throttles navigation revalidation,
  gates Chat/Documents for active Demo or authenticated workspace users, and redirects ended
  sessions to `/demo?ended=1`. `NavMenu` shows only Chat/Documents/Demo status for active guests
  and public Plans/Demo entry for anonymous visitors; authenticated-only pages stay `[Authorize]`.
  Chat, Documents and `ChatDocumentPicker` reuse existing pages with combined workspace/demo
  access versions and session-change reloads.
- **Guest pages/components:** new `/demo` public recovery/status page (status, expiry/remaining,
  refresh, exit, recovery links, Backend limits/usage), shared `DemoAccessCard` (availability,
  duration/retention, explicit start, loading/double-submit guard, 409/error handling, active
  continuation links), Landing Demo CTA/section, and `/plans` anonymous Demo trial section while
  preserving authenticated plan catalog/purchase/default selection. `/demo` added to `SeoCatalog`
  (`noindex, nofollow`) and `robots.txt`.
- **Localization:** added Demo and Landing Demo keys to both `SharedResources.resx` and
  `SharedResources.fa.resx` with parity; new UI uses theme variables, RTL/LTR logical styles and
  responsive rules.

### Files created
- `RagAssistant.Web/Demo/`: `DemoResult.cs`, `DemoApiResults.cs`, `DemoSessionPersistence.cs`,
  `DemoEndReason.cs`, `DemoRequestClassifier.cs`, `DemoFormat.cs`, `DemoSessionState.cs`,
  `IDemoSessionService.cs`, `DemoSessionService.cs`, `DemoExtensions.cs`.
- `RagAssistant.Web/Components/Demo/`: `DemoAccessCard.razor`, `DemoAccessCard.razor.css`.
- `RagAssistant.Web/Components/Pages/`: `Demo.razor`, `Demo.razor.css`.

### Files modified
- `RagAssistant.Client/Generated/RagAssistantApiClient.cs` (regenerated only).
- `Program.cs`, `Components/_Imports.razor`, `Authentication/AuthenticationHeaderHandler.cs`,
  `Tenancy/TenantRequestClassifier.cs`;
  `Documents/DocumentService.cs`, `Chat/ChatService.cs`, `Account/PlanUsageService.cs`,
  `Account/SubscriptionService.cs`;
  `Components/Layout/MainLayout.razor` (+ `.css`), `Components/Layout/NavMenu.razor`;
  `Components/Pages/Chat/Chat.razor`, `Components/Pages/Chat/ChatDocumentPicker.razor`,
  `Components/Pages/Documents.razor`, `Components/Pages/Plans.razor` (+ `.css`),
  `Components/Pages/Landing.razor`; `Seo/SeoCatalog.cs`; `wwwroot/robots.txt`;
  `wwwroot/css/landing-theme.css`; `Resources/SharedResources.resx`,
  `Resources/SharedResources.fa.resx`; all five required docs.

### Live/manual verification performed (2026-12-20)
- **Backend direct probes:** availability 200 (`canStart=true`, `sessionLifetimeSeconds=3600`,
  `dataRetentionSeconds=2073600`); `POST api/demo/sessions` 201; `GET api/demo/sessions/current`
  200 active; documents list/detail/delete-missing and chat list probes with `X-Demo-Token`;
  duplicate `POST sessions` with active token returned 409; repeated activation eventually
  returned 429 (Backend restriction, not bypassed).
- **Headless browser UI verification (15 checks passed):** Landing Demo section loads live
  availability; `/demo` renders availability and starts Demo; Start navigates to guest Chat;
  guest nav contains only `chat,documents,demo`; guest header shows Demo badge/time, Sign in,
  Create an account, Exit Demo; Chat document picker loads documents; Documents page renders;
  `/demo` status shows Backend usage/limits; token storage key is in protected session storage
  and not localStorage; Exit Demo shows ended/recovery state and removes the Demo session key;
  anonymous `/chat` and `/account` redirect to `/login`; anonymous `/plans` shows Demo trial with
  no purchase flow; no browser runtime exceptions observed.
- **Request/header verification through a local capturing proxy:** availability and `POST demo
  sessions` sent no Demo/Bearer/tenant header; `current`, Chat conversation list, Documents list,
  limits and usage requests carried `X-Demo-Token` only (no `Authorization`, no `X-Tenant-Id`).
  Simulated 409 surfaced a conflict error without active state/token storage; simulated 401 on
  Documents cleared Demo state, redirected to `/demo?ended=1` with recovery message and did not
  auto-create a new session; simulated 401 on `POST api/Chat/ChatStream` ended the guest session
  with the same recovery behavior and carried `X-Demo-Token` only.
- **Build:** `dotnet build RagAssistant.Web.csproj` succeeded with 0 warnings and 0 errors.
- **Not performed:** authenticated login/purchase browser flows (no credentials/paid configuration
  used), live document upload/delete mutation (avoided creating/deleting Backend data), and
  automated tests (explicitly out of scope; none created/modified/run).

### Known limitations / dependencies
- Protected session storage is per-tab; opening a new tab requires starting a new Demo session.
  If JS interop/storage is unavailable, state remains circuit-memory-only.
- Backend 401 responses do not distinguish expired vs revoked/invalid; UI message selection uses
  last server expiry/client clock only for wording, with Backend 401/`IsActive=false` authoritative.
- Backend enforces Demo activation rate limits (observed 429 after repeated manual verification);
  frontend displays the localized rate-limit/conflict error and never auto-retries.
- Existing generated `CurrentSubscriptionModel` expects a non-null `PurchaseStatus` while the
  live Demo subscription response contains `latestPurchaseStatus: null`; `/demo` therefore shows
  limits/usage (both verified) and does not call subscription UI. `SubscriptionService` still
  supports Demo header propagation for callers when Backend/contract allows it.
- Existing `GetUserChats` backend latency/timeouts were observed during verification; Chat UI
  remains functional but conversation load can be slow on the test Backend.

### Recommended next task (after Task 1.11)
Review the Demo workflow with real authenticated/guest browser sessions across Light/Dark and
EN/FA RTL/LTR layouts, verify a live document upload/delete and chat streaming response for an
active Demo guest when Backend rate limits allow, fix the Backend/generated subscription DTO
nullable status mismatch, and continue with the remaining pending items (Account security UI,
ReconnectModal translation, production SEO configuration, legacy template cleanup).

---

## Comprehensive UI/UX Audit, Bug Fixes & Browser Verification (Task 1.12 — 2026-12-20)

### Status summary
Completed a full audit of public, authenticated and anonymous Demo areas against the live
Backend. Fixed two real frontend defects (subscription DTO null deserialization; mobile guest
header overflow) and several localization/SEO/static-shell polish issues. Verified auth/workspace,
Documents upload/details, Demo upload/delete and header isolation, Plans catalog/default selection,
Free activation, Paid mock purchase, Usage updates and localized SEO/Reconnect modal. Chat
successful SSE is blocked by a Backend generation-provider defect that returns an SSE error event;
it is documented with exact API evidence and not worked around. Detailed findings/evidence are in
`Docs/Ai/reviews/Task1.12-Frontend-UIUX-Audit-2026-12-20.md`.

### Fixes applied
- **High — subscription deserialization:** added non-generated partial client serializer
  compatibility (`RagAssistant.Client/Serialization/Client.Serialization.cs`) so the live
  `latestPurchaseStatus: null` response no longer throws ApiException HTTP 200; `/usage` and
  `/plans` subscription cards now load. Resolves Task 1.11 subscription limitation.
- **Medium — mobile guest header:** `MainLayout.razor.css` now gives the session row full width
  with wrapping/min-width/ellipsis; verified 390 px viewport has no clipped guest controls and no
  horizontal page overflow.
- **Medium — ReconnectModal:** added EN/FA resources + `LocalizationService.GetForLanguage`,
  bilingual static spans with global `html[lang]` toggle, fixed malformed scoped CSS nesting,
  responsive width and focus-visible styling; verified FA/EN text.
- **Medium — SEO localization:** `SeoPageMetadata`/`SeoCatalog` now provide EN titles/descriptions
  and `GetOpenGraphLocale`; `SeoHeadUpdater` is language-aware/subscribed; Landing mounts it.
  Verified EN landing/login titles, descriptions, og:locale, robots.
- **Low — static/error UI localization:** EmptyLayout/LandingLayout error UI and Error page
  warning now use resx keys; EmptyLayout subscribes to language changes; LandingLayout uses
  bilingual static spans.
- **Known pending assessment:** Account security UI is an incomplete feature (Backend
  `change-password`/`logout-all` endpoints exist) — deferred to separate task; ReconnectModal
  translation fixed; production SEO remains configuration (`Seo:PublicBaseUrl` empty,
  `/sitemap.xml` 503 explicit message; no placeholder domain inserted); legacy `/counter`/
  `/weather` template routes deferred without destructive cleanup.

### Verification (live, 2026-12-20)
- **Build:** `dotnet build RagAssistant.Web.csproj` — 0 warnings, 0 errors.
- **Localization:** 926 EN / 926 FA keys, 0 missing referenced keys, 0 parity diffs; Register
  validation verified localized.
- **Auth/workspace:** Owner login success; Personal + Org A listed; Org A selected/active;
  Account and Organization (3 members for owner) render; logout returns to login. Workspace
  selection resets on full reload by existing circuit-scoped design (documented, not a bug).
- **Documents:** authenticated list/upload/details verified; upload notice #48, row appears,
  details metadata shown; Edit/Delete correctly hidden because live owner/admin JWT lacks
  `documents.delete` and Backend DELETE returns 403 (Backend provisioning gap). Demo upload/delete
  verified in Demo workspace: upload #49, details delete action visible, confirm removes file.
- **Plans/purchase/usage:** live catalog Free/Demo/RA UI Test Basic/RA UI Test High; default
  selection Free; Account UI creates + selects audit organization; Free activation success;
  Paid ra-basic purchase success via `mock`, `isTestTransaction=true`; `/usage` reflects new plan
  with no error.
- **Demo:** activation reaches guest Chat; mobile header fits 390 px; Documents table contained in
  horizontal scroll wrapper; upload/delete works; exit/recovery works. Capturing proxy re-verified
  header isolation: availability/POST sessions no Demo/Auth/Tenant headers; current, GetUserChats,
  documents, limits, usage carry `X-Demo-Token` only, no Authorization/X-Tenant-Id.
- **Chat/SSE:** `POST /api/Chat/ChatStream?operation=1` returns 200 text/event-stream then
  `event: error` / `data: "An error occurred while generating the response."` (raw API evidence).
  Chat UI shows alert and marks turn not persisted. Successful streaming, cancellation, citations
  and document-context behaviour are blocked by this Backend defect.
- **Performance:** direct Backend `GetUserChats` measured 137 ms first then 43–45 ms; frontend has
  only bounded 400 ms post-turn retry for conversation id resolution. Earlier 7–20 s latency did
  not reproduce and is attributed to Backend cold/transient state, not Frontend/network.
- **SEO/config:** robots includes private disallows including `/demo`; `/sitemap.xml` returns 503
  "configure Seo:PublicBaseUrl" (expected); no runtime browser exceptions.
- **Leftover test artifact:** one 104-byte upload (#48) remains in the original test organization;
  cleanup delete is blocked by Backend 403 (no account with `documents.delete`); noted for admin
  cleanup. Audit organization/purchases created through supported UI remain in test Backend.

### Files changed (Task 1.12)
- `RagAssistant.Client/Serialization/Client.Serialization.cs` (new).
- `Components/Layout/MainLayout.razor.css`, `Components/Layout/ReconnectModal.razor` + `.css`,
  `Localization/LocalizationService.cs`, `wwwroot/app.css`.
- `Components/Layout/EmptyLayout.razor`, `Components/Layout/LandingLayout.razor`,
  `Components/Pages/Error.razor`, `Seo/SeoPageMetadata.cs`, `Seo/SeoCatalog.cs`,
  `Components/Seo/SeoHeadUpdater.razor`, `Components/Pages/Landing.razor`.
- `Resources/SharedResources.resx`, `Resources/SharedResources.fa.resx`.
- Docs: this file, rules, architecture, user guide, changelog, and
  `Docs/Ai/reviews/Task1.12-Frontend-UIUX-Audit-2026-12-20.md`.

### Outstanding / recommended next task (after Task 1.12)
1. Fix Backend chat generation provider (ChatStream returns SSE error for valid requests) and
   re-verify successful streaming/cancellation/citations/document scope.
2. Seed/allow `documents.delete`/`documents.update` permissions for test owners/admins or use
   admin cleanup to remove audit upload #48 and enable authenticated document delete verification.
3. Implement Account security UI (change password/logout-all) as a separate scoped task.
4. Configure production `Seo:PublicBaseUrl` and publish sitemap; consider server-side initial
   language selection if SEO crawlers need English server-rendered metadata.
5. Safe legacy template cleanup (`/counter`, `/weather`, unused assets) in a dedicated task.
6. Optional polish: localize known role slugs and Backend English document messages if desired.