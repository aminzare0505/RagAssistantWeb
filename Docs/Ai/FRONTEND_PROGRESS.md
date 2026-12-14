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
   Task 0.1.
2. **What has been completed?** See "Completed baseline" below.
3. **What is still incomplete?** Dark/light theme switching, localization infrastructure, SEO assets
   (robots/sitemap/canonical/OG), and cleanup of legacy template pages. See "Incomplete / pending".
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
| Dark/light theme switching | Not implemented | No theme layer or toggle; blue/light-blue/white only |
| Localization infrastructure | Not implemented | Strings centralized per area; no `.resx`/`IStringLocalizer` |
| `robots.txt` / sitemap | Not implemented | No SEO crawling assets exist |
| Canonical / Open Graph / JSON-LD | Not implemented | Only landing title + meta description exist |
| Root `<html lang>` | Inconsistent | `App.razor` sets `lang="en"`; RTL containers set `lang="fa"` |
| Stale test project reference | **Broken** | `RagAssistant.Web.slnx` references a deleted test project (see below) |
| Legacy template pages | Present | `/counter`, `/weather` are template leftovers |
| Live API verification | Blocked | API at `https://localhost:7189` not reachable in the dev environment |
| `Forms/`, `DocumentForm/` | Present | Standalone HTML demos; decide whether to keep or remove |

---

## Known issues / unresolved items

1. **Stale solution reference (build blocker for solution-wide builds).**
   `RagAssistant.Web.slnx` still lists `RagAssistant.Web.Tests/RagAssistant.Web.Tests.csproj`, but
   that directory was intentionally deleted. A solution-wide build will fail to resolve it.
   **Do not recreate the test project** (see no-testing policy). Recommended user action: remove the
   stale `<Project>` entry from `RagAssistant.Web.slnx`, or build the Web project directly
   (`dotnet build RagAssistant.Web/RagAssistant.Web.csproj`). This is recorded, not auto-fixed,
   because Task 0.1 is documentation-only.
2. **Prerendering disabled** → initial HTML is the app shell only; SEO depends on the circuit.
3. **No `/me` endpoint** → identity/permissions come only from JWT claims (display only).
4. **Sessions are per-tab** (`ProtectedSessionStorage`); a new tab requires a new sign-in.
5. **Multipart uploads** cannot be replayed after a 401 (streaming body); surfaces as session expired.
6. **No document download/preview, sorting, or indexing-status endpoints** in the API contract.

---

## Pending manual configuration / verification

- Point `Api:BaseUrl` (`appsettings.json`) at a reachable Backend and ensure the Backend JWT secret
  is configured before attempting live login.
- Decide the fate of the stale test-project reference in `RagAssistant.Web.slnx` (see above).
- Decide whether to keep or remove legacy template pages and the standalone `Forms/` /
  `DocumentForm/` folders.

---

## Recommended next task

**Task 0.2 — Theme & Localization Foundation (proposal):** Introduce a CSS custom-property theme
layer with a light/dark toggle, and a minimal localization seam (culture + RTL/LTR handling) without
changing existing page designs. This directly addresses the two largest baseline gaps and is a
prerequisite for consistent future UI work.

> Alternative if SEO is prioritized: **Task 0.2 — Public SEO Baseline** (robots.txt, sitemap,
> canonical/OG metadata, `lang` consistency) after documenting the prerendering constraint. Choose
> one direction with the user before starting.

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
