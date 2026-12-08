# Task 7 — Chat and Documents backend integration

## Goal

Replace the mock data behind the Chat and Documents pages with the real backend
contracts exposed by the running API at `https://localhost:7189`. Inputs and
outputs may be reshaped in the frontend to match the service. The backend is
**read-only** in this task: no file under `../RagAssistantApi` may change.
Project architecture (feature folders, `src/api` transport, TanStack Query for
server state, URL-owned list state) stays as it is.

## Verified contracts (source of truth)

`Curl.json` is an OpenAPI export and is **stale**: it still documents
`POST /api/Chat/Chat` and `POST /api/Chat/ChatAboutFile`, which the running
service no longer exposes (both are commented out in `ChatController.cs`).
The live document `https://localhost:7189/swagger/v1/swagger.json` is
authoritative and matches the current controller source.

### Chat

| Method | Route | Body / query | Response |
|---|---|---|---|
| GET | `/api/Chat` | `page` (default 1), `pageSize` (default 20) | `ApiResponse<PagedResult<ChatConversationDto>>` |
| GET | `/api/Chat/{id}` | `page` (1), `pageSize` (50) | `ApiResponse<ChatDetailsDto>` |
| POST | `/api/Chat/stream` | body `Conversation[]`; query `conversationId?`, `title?` | `text/event-stream`: `data: "<chunk>"` frames, `data: "[DONE]"`, or `event: error` |

- `Conversation` = `{ messageType: 0..4, text: string, documentId: int|null }`.
- `MessageEnum`: 0 Unknown, 1 User, 2 System, 3 Assistant, 4 Manager.
- `ChatDetailsDto` = conversation header + `messages[]` of
  `{ message: ChatMessageDto, sources: ChatMessageSourceDto[] }`.
- Source DTO exposes only `documentId`, `chunkId`, `pageNumber`, `score` -
  there is no document name or snippet, so the UI must not invent them.
- Persistence happens only when the request body ends with a user message and
  the model produced text; a new conversation is created when
  `conversationId` is omitted.

### Documents

| Method | Route | Body / query | Response |
|---|---|---|---|
| GET | `/api/documents` | `search?`, `page` (1), `pageSize` (20, max 100) | `ApiResponse<PagedResult<DocumentDto>>` |
| GET | `/api/documents/{id}` | - | `ApiResponse<DocumentDto>` (404 when missing) |
| POST | `/api/documents` | `CreateDocumentRequest` (`type`, `fileName`, `collectionName`, `sizeInBytes`, `file`) | 201 `ApiResponse<DocumentDto>` |
| PUT | `/api/documents/{id}` | `UpdateDocumentRequest` (no file) | `ApiResponse<DocumentDto>` |
| DELETE | `/api/documents/{id}` | - | `ApiResponse<bool>` (409 when file content or citations exist) |

- `FileType`: 0 Unknown, 1 pdf, 2 doc(.doc/.docx), 3 xls(.xls/.xlsx), 4 txt, 5 csv.
- `FileStatus`: 0 Unknown, 1 uploaded, 2 indexed, 3 failed, 4 processing, 5 processed.
- Backend creates `CollectionName` as `normalize(collectionName) + "_" + date`.
- The list endpoint supports **only** `search`, `page`, `pageSize`: no status,
  type, or sort parameter exists.

## Known backend inconsistencies to report (no backend edits)

1. `POST /api/documents` binds `CreateDocumentRequest` with `[FromBody]` while
   the DTO contains `IFormFile File`. Multipart/form-data is not readable by
   the JSON body binder and a JSON body cannot deserialize `IFormFile`, so the
   create/upload path cannot be verified end to end and may answer 415/500.
   The frontend still sends the semantically correct `multipart/form-data`
   request and surfaces the server error instead of faking success.
2. `DocumentService.CreateAsync` throws `ArgumentNullException` when `File` is
   null, so a metadata-only create cannot succeed.
3. Chat and document endpoints are guarded by `[RequirePermission]`; the
   repository's permission seed script is marked *proposed, not executed*, so
   a signed-in user without the seeded permissions receives 403.
4. No credentials are available in this workspace, so authenticated live
   verification needs a test account from the project owner.

## Steps

- [x] 1. Read `Curl.json`, the live Swagger document, and the backend
      controllers/DTOs/enums (read-only).
- [x] 2. Read the current frontend chat and documents code and identify the
      remaining mock surfaces.
- [ ] 3. Align `src/api/types/documents.ts` and `src/api/types/chat.ts` with the
      verified contract (comment accuracy: runtime-verified where proven).
- [ ] 4. Chat: keep `api/chat-api.ts` + `hooks/use-chat.ts`, fix SSE parsing and
      error propagation, map DTOs to the view model.
- [ ] 5. Chat: rewire `routes/chat-page.tsx` - URL-owned active conversation
      (`/chat/:conversationId`), refetch after send, error/loading states,
      honest source rendering, remove the preview banner.
- [ ] 6. Chat: remove or disable unsupported actions (delete conversation,
      regenerate, history search) with visible reasons instead of no-ops.
- [ ] 7. Documents: server-driven list (search + page + pageSize) in
      `api/documents-api.ts` and `hooks/use-documents.ts`; drop client-side
      filtering/sorting that the backend cannot satisfy.
- [ ] 8. Documents: real multipart upload + delete + details through the API
      layer; delete the mock upload hook usage and preview copy.
- [ ] 9. UI/i18n: adjust deprecated filter controls, status labels, Arabic
      `_S` copy, and both `fa`/`en` catalogs; no preview wording for these
      two pages.
- [ ] 10. Tests: rewrite chat/documents page tests against a stubbed API layer;
      keep pure-lib tests; add SSE parser and upload/DTO mapping tests.
- [ ] 11. Gates: `npm run typecheck`, `npm run lint`, `npm run test`,
      `npm run build` from `frontend/rag-assistant-ui/`.
- [ ] 12. Live probe: anonymous requests through the Vite proxy to confirm
      routes answer 401 (routing), and document the credentialed gap.
- [ ] 13. Docs: update `PROJECT_CONTEXT.md`, `Docs/Ai/frontend-api-integration.md`,
      `Docs/Ai/frontend-architecture.md`, and append `Docs/Ai/CHANGELOG_AI.md`.
- [ ] 14. Review report under `Docs/Ai/reviews/` with the backend
      inconsistencies, the UI changes made instead, and the unverified areas.

## Decisions taken

| Area | Decision |
|---|---|
| Active conversation | Move from component state to `/chat/:conversationId` so a reload/refresh keeps the conversation; matches the architecture document's planned route |
| New conversation | Send with `conversationId=null`, refetch the list on completion, then navigate to the new newest conversation id |
| Documents filters | Remove status/type/sort controls because the backend list endpoint supports neither; keep search, page size, pagination |
| Upload | Single `multipart/form-data` request per file with camelCase field names; validation stays client-side UX only |
| Mocks | Delete the chat/documents mock usage from runtime code; keep files only until the step that removes them, then delete `features/chat/mock` and `features/documents/mock` |
| Tests | Stub the API modules with `vi.mock`, not `fetch`, so page tests exercise real hook wiring |

## Verification limits (must be stated in the final report)

- No test credentials exist in the workspace, so authenticated chat/document
  flows cannot be executed against the live service from here.
- The SSE stream was parsed against the controller source, not observed live.
- Upload cannot be confirmed live because of the `[FromBody]`/`IFormFile`
  inconsistency above.
