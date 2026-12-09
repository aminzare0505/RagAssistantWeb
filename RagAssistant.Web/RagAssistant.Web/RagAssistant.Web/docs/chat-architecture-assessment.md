# Chat Page and Real-Time Streaming — Architecture and API Assessment

> **Status:** Phase 0 deliverable (analysis only at the time of writing).
> **Date:** 2026-12-08
> **Scope:** `RagAssistant.Web`, `RagAssistant.Client`. The Backend
> (`H:\AiProjects\RagAssistantApi`) was read only to confirm the public contract; it was not
> modified.

---

## 1. Existing application architecture

| Area | Finding |
|---|---|
| Hosting | Blazor Web App, `net10.0`, **Interactive Server** only, prerendering disabled |
| Routing | `CascadingAuthenticationState` + `AuthorizeRouteView`; pages use `[Authorize]` |
| Layout | `MainLayout` (sidebar + top row + content), `EmptyLayout` for the sign-in page |
| Navigation | Home and Documents entries; no chat entry yet |
| Authentication | Circuit-scoped token store, protected session persistence, bearer handler with proactive refresh and one 401 replay, custom `AuthenticationStateProvider` |
| API client | Generated NSwag `IClient` created per circuit from `CircuitHttpClient`; base URL/timeout from `Api:BaseUrl` / `Api:TimeoutSeconds` |
| Documents page | `/documents` with `IDocumentService` (scoped) wrapping `IClient`; result type, validation, presentation mapping, scoped CSS, inline dialogs |
| Theme | Bootstrap 5 CSS + `app.css` + Razor scoped CSS; no theme switcher |
| Localization | None (English strings; no `.resx` / `IStringLocalizer` / RTL infrastructure) |
| Notifications | Inline Bootstrap alerts; no toast service |
| Markdown | No Markdown library is present in the approved stack or the local NuGet cache |

The chat feature must reuse the authentication stack, the circuit-scoped `HttpClient`, the design
language and the service/result pattern established by the documents page. No duplicate token,
HTTP or notification infrastructure is introduced.

---

## 2. Available Chat API operations (generated client, verified)

| Operation | Generated signature | HTTP | Notes |
|---|---|---|---|
| List conversations | `Task<ChatConversationDtoPagedResultApiResponse> GetUserChatsAsync(int? page = null, int? pageSize = null, CancellationToken ct = default)` | `GET api/Chat/GetUserChats` | Newest activity first; page 1-based; pageSize 1..100, default 20 |
| Conversation details | `Task<ChatDetailsDtoApiResponse> GetChatDetailsAsync(long? id = null, int? page = null, int? pageSize = null, CancellationToken ct = default)` | `GET api/Chat/GetChatDetails` | Messages ordered by ascending `Sequence`; pageSize 1..100, default 50 |
| Stream answer | `Task ChatStreamAsync(long? conversationId = null, string? title = null, IEnumerable<Conversation>? body = null, CancellationToken ct = default)` | `POST api/Chat/ChatStream` | **Returns `Task`, not a stream** — see §4 |

**Not exposed by the generated client:** create conversation, rename conversation, delete
conversation, delete message, edit message, create/update message sources. The backend contains
request DTOs for those operations, but no controller endpoints are published, so the UI must not
offer them.

Permissions (verified in `PermissionConstants`): `chat.read` for list/details, `chat.create` for
streaming. The API enforces them; UI gating is convenience only.

### 2.1 Request and response DTOs

```text
Conversation (request body item)
  MessageEnum MessageType      // 0 Unknown, 1 User, 2 System, 3 Assistant, 4 Manager
  string? Text
  int? DocumentId

ChatConversationDto
  long Id, long UserId, string? Title,
  DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, bool IsDeleted

ChatConversationDtoPagedResult
  ICollection<ChatConversationDto>? Items, int Page, int PageSize, int TotalCount, int TotalPages

ChatDetailsDto
  ChatConversationDto Conversation
  ICollection<ChatMessageDetailsDto>? Messages
  int Page, int PageSize, int TotalMessages

ChatMessageDetailsDto
  ChatMessageDto Message
  ICollection<ChatMessageSourceDto>? Sources

ChatMessageDto
  long Id, long ConversationId, MessageEnum Role, string? Content, int Sequence,
  string? Model, int? PromptTokens, int? CompletionTokens, int? TotalTokens,
  DateTimeOffset CreatedAt

ChatMessageSourceDto
  long Id, long MessageId, int? DocumentId, long? ChunkId, int? PageNumber, double? Score
```

Envelopes follow the standard `{ IsSuccess, Value, Message, Errors, StatusCode }` shape.

---

## 3. ChatStreamAsync — exact generated behaviour

`Client.ChatStreamAsync` (generated, lines 729–846):

1. `POST api/Chat/ChatStream?conversationId=…&title=…`.
2. Body serialized with `System.Text.Json` into `ByteArrayContent`, `Content-Type: application/json`.
3. No `Accept` header is set.
4. `SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)`.
5. On **200** it executes `return;` immediately — the response body is never read.
6. `response_` is disposed in the `finally` block and `request_` in a `using` block.
7. On 400/401 it deserializes `ConversationListApiResponse` and throws; other statuses throw a
   plain `ApiException`.
8. `CancellationToken` is propagated to `SendAsync` only.

**Conclusion:** this is **not** a streaming implementation. It opens the response with
`ResponseHeadersRead`, then discards and disposes the body before the caller can read it. It cannot
be reused for progressive rendering.

---

## 4. Streaming protocol (verified against the backend controller)

`ChatController.ChatStreamAsync` writes:

- `Content-Type: text/event-stream; charset=utf-8`
- `Cache-Control: no-cache`, `X-Accel-Buffering: no`
- One SSE event per model chunk: `data: "<json-encoded text>"\n\n`, flushed after each chunk.
- `data: "[DONE]"\n\n` after the last chunk.
- On failure: `event: error\ndata: "An error occurred while generating the response."\n\n`.

So the protocol is **Server-Sent Events carrying JSON-encoded plain-text chunks**. There is no
structured event model for conversation ids, message ids or sources. Sources are resolved before
streaming starts but are only **persisted**; they are not sent on the stream.

### 4.1 Persistence and conversation id

- The request body is the full conversation history; the last item must be the user message.
- When `conversationId` is omitted, the backend creates a new conversation **after** the answer is
  streamed and `[DONE]` is sent, using the supplied `title`.
- The stream does **not** return the new conversation id. The client must refresh
  `GetUserChats` and locate the new conversation (title match, newest id) before it can continue
  that conversation.
- When `conversationId` is supplied, the turn is appended to the owned conversation.
- Cancellation during streaming aborts generation and **skips persistence** (the controller's
  cancellation catch returns before `PersistExchangeAsync`).

---

## 5. Decision: Case B — implement a real streaming client

The generated method is unusable for streaming and the generated file must not be edited. A custom
client is added under `RagAssistant.Client/Streaming/`:

```text
RagAssistant.Client/Streaming/
  IChatStreamingClient.cs
  ChatStreamingClient.cs
  ChatStreamingException.cs
```

Design:

- Constructor takes an `HttpClient`; it never creates or configures one.
- `IAsyncEnumerable<string> StreamTextAsync(IReadOnlyList<Conversation> history, long? conversationId, string? title, CancellationToken ct)`.
- Builds the same request as the generated method (`POST api/Chat/ChatStream`, JSON body,
  `Accept: text/event-stream`).
- `HttpCompletionOption.ResponseHeadersRead`, then `ReadAsStreamAsync` and a line-based SSE parser;
  each `data:` payload is JSON-decoded and yielded immediately. No full-response buffering.
- `[DONE]` ends the enumeration; `event: error` throws `ChatStreamingException` with a user-safe
  message; non-200 responses read a bounded body, parse the envelope message when possible and
  throw.
- `HttpResponseMessage`, the response stream and the reader are disposed with `using`/`await using`
  as soon as enumeration ends or is cancelled.

### 5.1 Authentication and HttpClient reuse

The streaming client must send bearer tokens through the existing
`AuthenticationHeaderHandler`. `CircuitHttpClient` is extended to own a second `HttpClient` that
shares the **same handler instance** and base address, with `Timeout = Timeout.InfiniteTimeSpan`.
This is required because `HttpClient.Timeout` would otherwise bound the whole response, truncating
legitimate long-running answers. Cancellation remains available through the request token (the
Stop button). The normal `IClient` keeps the configured `Api:TimeoutSeconds`.

Registration (Web, scoped per circuit):

```csharp
services.TryAddScoped<IChatStreamingClient>(
    p => new ChatStreamingClient(p.GetRequiredService<CircuitHttpClient>().StreamingClient));
services.TryAddScoped<IChatService, ChatService>();
```

No second base URL, token store or handler chain is created.

---

## 6. Proposed Chat page architecture

```text
Components/Pages/Chat/
  Chat.razor (+ .css)              page state, streaming orchestration, scroll
  ChatSidebar.razor (+ .css)       conversation list, new chat, load more
  ChatMessageView.razor (+ .css)   markdown blocks, code copy, sources, timestamps
  ChatSources.razor (+ .css)       citations with resolved document names
  ChatComposer.razor (+ .css)      multiline input, Enter/Shift+Enter, stop
  ChatTypingIndicator.razor (+ .css)

Chat/
  IChatService.cs / ChatService.cs    wraps IClient + IChatStreamingClient
  ChatResult.cs                       success/message/errors/status
  ChatMessages.cs                     user-facing strings
  ChatPermissions.cs                  chat.read / chat.create
  ChatMessageView.cs                  UI model (persisted flag, streaming flag, stopped flag)
  ChatMarkdown.cs                     safe block/inline Markdown renderer
  ChatMarkdownBlock.cs

wwwroot/js/chat.js                    sticky auto-scroll, composer Enter handling, clipboard
```

Behaviour decisions:

- Sidebar lists conversations from `GetUserChats` (page size 50, “Load more” for further pages).
  No delete/rename because no endpoint exists.
- Selecting a conversation loads the **latest** page of messages (page size 100, then the last page
  when `TotalMessages` exceeds it) with sources. “Load earlier messages” prepends the previous page.
- New chat starts with no conversation id; the composer sends the local history (the new user
  message only) and the backend creates the conversation.
- After streaming, the page reloads the conversation details so persisted ids, timestamps and
  sources replace the local placeholders. For a new conversation it polls `GetUserChats` briefly
  (title match, unseen id) to resolve the id; if it cannot, it keeps the local answer, marks it
  unpersisted and tells the user instead of silently creating duplicates.
- Stop cancels the request token, keeps the received text, marks the message as stopped and
  unpersisted, and excludes it from subsequent history requests.
- Markdown is rendered by a small, HTML-encoding renderer (headings, paragraphs, emphasis, inline
  code, fenced code, lists, blockquotes, rules, links, simple tables). Raw HTML is never passed
  through. Code blocks are Blazor components with a copy button.
- Streaming re-renders are throttled (~80 ms) and only the streaming message recomputes its
  Markdown; unchanged messages skip rendering.
- Auto-scroll is “sticky”: it follows new content only while the user is near the bottom.

---

## 7. Authentication and authorization integration

- The page uses `[Authorize]`; `AuthorizeRouteView` redirects anonymous users.
- `chat.read` gates the sidebar/details; `chat.create` gates sending. When the token carries no
  permission claims, actions stay visible and the API remains authoritative (403 is surfaced).
- Streaming requests use the same circuit-scoped handler chain; the browser never sees tokens.
- 401 during streaming maps to “session expired”; the token store’s refresh behaviour is unchanged.

---

## 8. Files expected to be created or modified

**Create (Client):** `Streaming/IChatStreamingClient.cs`, `Streaming/ChatStreamingClient.cs`,
`Streaming/ChatStreamingException.cs`.

**Create (Web):** the chat page and components listed in §6, the `Chat/` services and models,
`wwwroot/js/chat.js`, `docs/chat-architecture-assessment.md`.

**Modify (Web):** `Program.cs` (register chat services), `Authentication/CircuitHttpClient.cs` and
`Authentication/AuthenticationExtensions.cs` (streaming `HttpClient` sharing the handler),
`Components/_Imports.razor`, `Components/Layout/NavMenu.razor` (+ `.razor.css`) (Chat entry).

**Tests:** SSE parser tests (chunked, split lines, `[DONE]`, error events, cancellation), chat
service mapping tests, Markdown renderer tests, chat page render tests.

**Never touch:** Backend projects, `Generated/RagAssistantApiClient.cs`, `nswag.json`.

---

## 9. Risks and unresolved questions

1. **New conversation id is not returned by the stream.** Resolved by a bounded list poll and title
   match; if it fails the UI says so and disables appending until a new chat is started.
2. **Sources are not streamed.** They appear only after reloading persisted details; the just-
   streamed answer shows no sources until persistence completes.
3. **Source names require a document lookup.** Only `DocumentId` is returned; names are resolved
   through `IDocumentService` and cached; failures fall back to “Document #id”.
4. **Cancellation does not stop backend generation.** It aborts the HTTP request; the backend’s
   cancellation handling stops its loop, but no server-side cancel endpoint exists.
5. **No conversation delete/rename endpoints.** Not offered in the UI.
6. **History is bounded by page size (100).** Older messages are loaded on demand; only loaded
   messages are sent as model history.
7. **No Markdown library is available offline.** A purpose-built safe renderer is used; it covers
   the common subset and degrades gracefully for incomplete streaming Markdown.
8. **Persian/RTL:** the application has no localization or RTL infrastructure. Message content
   uses `dir="auto"` so Persian text renders correctly; chrome strings remain English, consistent
   with Login and Documents.
9. **Live verification is blocked:** the API at `https://localhost:7189` is not reachable in this
   environment. Streaming is verified with a fake `HttpMessageHandler` that emits SSE chunks and
   with parser/unit tests, not against a running model.
10. **`HttpClient.Timeout` on the streaming client is infinite by design**; cancellation is
    explicit. The normal API client keeps `Api:TimeoutSeconds`.

---

## 10. Verification plan

1. `dotnet build RagAssistant.Web.slnx` — 0 errors.
2. `dotnet test RagAssistant.Web.slnx` — existing tests plus new chat tests.
3. Streaming parser tests prove incremental delivery: a handler that holds the response open and
   releases chunks one at a time; assert the first chunk is observed before the response completes.
4. Cancellation test: cancel after the first chunk; enumeration stops and resources are disposed.
5. HTTP error test: 401/400 responses surface the mapped message.
6. Markdown tests: code fences (open and unterminated), tables, links, HTML escaping.
7. Page render tests: empty state, conversation list, permission-gated composer.
8. No live API verification is claimed.

---

## 11. As-built (implementation complete, 2026-12-08)

The page was implemented as designed in Â§5â€“Â§7. Deviations and final details:

- **Component name:** the message component is `ChatMessage.razor` (not `ChatMessageView.razor`);
  the UI model type is `ChatMessageView` in `Chat/ChatMessageView.cs`.
- **Files created (Client):** `Streaming/IChatStreamingClient.cs`, `Streaming/ChatStreamingClient.cs`,
  `Streaming/ChatStreamingException.cs`, `Streaming/SseEventReader.cs` (internal incremental SSE
  parser: fields `event`/`data`, multi-line data joined with `\n`, comments ignored, `[DONE]` and
  `event: error` recognised, JSON-string payloads decoded).
- **Files created (Web):** `Chat/ChatService.cs`, `Chat/IChatService.cs`, `Chat/ChatResult.cs`,
  `Chat/ChatMessages.cs`, `Chat/ChatPermissions.cs`, `Chat/ChatMessageView.cs`, `Chat/ChatRole.cs`,
  `Chat/ChatMarkdown.cs`, `Chat/ChatMarkdownBlock.cs`, `Chat/ChatServiceException.cs`,
  `wwwroot/js/chat.js`, and `Components/Pages/Chat/{Chat,ChatSidebar,ChatMessage,ChatSources,ChatComposer,ChatTypingIndicator}.razor`
  with matching `.razor.css`.
- **Files modified (Web):** `Program.cs` (`AddScoped<IChatService, ChatService>()`),
  `Authentication/CircuitHttpClient.cs` (second `StreamingClient` sharing the handler, infinite
  timeout), `Authentication/AuthenticationExtensions.cs` (scoped `IChatStreamingClient`),
  `Components/_Imports.razor` (`System.Globalization`, `RagAssistant.Web.Chat`),
  `Components/Layout/NavMenu.razor` + `.razor.css` (Chat entry and icon).
- **`ChatRole`:** numeric constants (User=1, Assistant=3) because NSwag emitted `MessageEnum` as
  `_0.._4`.
- **Razor string-parameter binding:** `Error` on `ChatSidebar`/`ChatComposer` is bound with
  `Error="@_field"`; a bare `Error="_field"` is a literal string for `string` parameters.
- **Tests added:** `ChatMarkdownTests` (12), `ChatServiceTests` (10), `ChatStreamingClientTests` (6,
  including incremental-delivery and cancellation), `ChatPageTests` (4), plus chat operations on
  `FakeApiClient` and `TestSupport/StreamingHttp.cs` (a channel-backed progressive stream, a
  non-buffering `HttpContent`, and a streaming handler).
- **Results:** `dotnet build RagAssistant.Web.slnx` â€” 0 warnings, 0 errors;
  `dotnet test RagAssistant.Web.slnx` â€” **147 passed, 0 failed**.
- **No live API verification:** the API at `https://localhost:7189` was unreachable; all streaming
  behaviour is verified with fake handlers and unit tests only.
