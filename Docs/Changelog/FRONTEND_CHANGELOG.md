# RagAssistant Frontend — Changelog

> Append-only. Add a new entry after every task; never delete previous entries.
> Format: Task ID, title, date, summary, files created/modified, API integrations,
> breaking changes, known issues.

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
