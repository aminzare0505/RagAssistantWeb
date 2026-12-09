# Documents Management Page — Architecture and API Assessment

> **Status:** Phase 0 deliverable (analysis only at the time of writing). No application source
> file was modified while producing sections 1–9.
> **Date:** 2026-12-08
> **Scope:** `RagAssistant.Web`, `RagAssistant.Client`. The Backend
> (`H:\AiProjects\RagAssistantApi`) was read only to confirm the public contract; it was not
> modified.

---

## 1. Existing architecture

### 1.1 Hosting and rendering model

| Aspect | Finding |
|---|---|
| Project | `RagAssistant.Web`, `Microsoft.NET.Sdk.Web`, `net10.0`, nullable + implicit usings enabled |
| Hosting | Blazor Web App with **Interactive Server** components only (`AddRazorComponents().AddInteractiveServerComponents()`, `MapRazorComponents<App>().AddInteractiveServerRenderMode()`) |
| Prerendering | **Disabled** (`new InteractiveServerRenderMode(prerender: false)` in `App.razor`); the HTTP response contains only the app shell |
| Endpoint authorization | Component endpoints are `AllowAnonymous()` at the HTTP level; authorization is enforced inside the circuit by `AuthorizeRouteView` |
| Consequence for this task | All API calls run on the Web server inside the circuit; the browser never receives the API base URL or a token |

### 1.2 Routing, layout and navigation

- `Components/Routes.razor` uses `CascadingAuthenticationState` + `AuthorizeRouteView` with
  `MainLayout` as the default layout and `RedirectToLogin` for anonymous users.
- `MainLayout.razor` renders the sidebar (`NavMenu`), a top row with the signed-in user chip and
  sign-out button, and the page body.
- `NavMenu.razor` still lists the template entries **Home / Counter / Weather**. There is no
  documents entry.
- Pages declare `@attribute [Authorize]` (for example `Home.razor`).

### 1.3 Authentication and authorization

- `Authentication/` contains the full token custody stack: `SessionTokenStore` (circuit-scoped,
  single-flight refresh), `ProtectedSessionTokenPersistence` (`ProtectedSessionStorage`),
  `AuthenticationHeaderHandler` (bearer attach, proactive refresh, one retry after a 401 when the
  body can be buffered), `RagAuthenticationStateProvider`, `AuthenticationService`.
- `AuthenticationUser` projects the JWT claims: `UserId`, `UserName`, `Email`, `Roles`,
  `Permissions`, plus `HasPermission(string)`.
- Permission claim type is `permission`; the API's constants are `documents.read`,
  `documents.create`, `documents.update`, `documents.delete` (verified in
  `Amin.AspNetCore.Authentication/Constants/PermissionConstants.cs`).
- The API remains the authorization authority. UI gating is convenience only.

### 1.4 Dependency injection

| Service | Lifetime | Registration |
|---|---|---|
| `IClient` (generated) | scoped | `AuthenticationExtensions.AddRagAssistantAuthentication` |
| `CircuitHttpClient` | scoped | same |
| `AuthenticationHeaderHandler` | scoped | same |
| `ITokenStore`, `IAuthenticationService`, `AuthenticationStateProvider` | scoped | same |
| `"RagAssistantApi.Refresh"` named `HttpClient` | factory-managed | `RagAssistant.Client.DependencyInjection` |
| `ApiClientOptions` (`Api:BaseUrl`, `Api:TimeoutSeconds`) | options | same |

There is **no** document service registered yet.

### 1.5 API client registration

`AddRagAssistantApiClient(builder.Configuration)` binds and validates `Api:BaseUrl` /
`Api:TimeoutSeconds` and registers the token-free refresh channel. The authenticated `IClient` is
created per circuit from `CircuitHttpClient`, so the bearer handler can see the circuit-scoped token
store. Any new Web service must depend on `IClient` (scoped) and must be registered as scoped.

### 1.6 Theme, localization and CSS

- Bootstrap 5 is vendored under `wwwroot/lib/bootstrap/dist` and loaded in `App.razor`; only CSS is
  loaded (no Bootstrap JS bundle), so interactive behaviour is implemented in Blazor, not via
  Bootstrap JS.
- `wwwroot/app.css` holds the global palette (blue `#1b6ec2`, focus rings, validation colours) and
  the authentication shell styles.
- Components use Razor **scoped CSS** (`*.razor.css`), e.g. `Login.razor.css`.
- **No localization infrastructure** exists (no `.resx`, no `IStringLocalizer`, no RTL support).
  User-facing strings are English literals; the authentication flow centralises them in
  `AuthenticationMessages` as the documented localization seam. The API returns its own localized
  messages.
- **No theme switcher** and no CSS custom-property theme layer.

### 1.7 Error handling and notifications

- `AuthenticationService` maps HTTP status codes and transport failures onto user-facing strings;
  exceptions never reach the UI.
- There is no global notification/toast service. Pages render inline Bootstrap alerts.
- `MainLayout` and `EmptyLayout` both contain the `#blazor-error-ui` bar for unhandled circuit
  errors; `Error.razor` / `NotFound.razor` handle HTTP-level failures.

### 1.8 Reusable components and helpers

| Item | Reuse decision |
|---|---|
| `MainLayout`, `NavMenu`, `EmptyLayout`, `RedirectToLogin` | Reuse; extend `NavMenu` with a Documents entry |
| `IClient` + generated DTOs | Reuse exclusively; no DTOs re-declared |
| `AuthenticationUser` / `HasPermission` / `AuthenticationClaimTypes` | Reuse for UI gating |
| `AuthenticationMessages` pattern | Reuse the pattern: a `DocumentMessages` class for strings |
| Bootstrap classes, `app.css`, scoped CSS conventions, login visual language | Reuse |
| Toast/notification service, modal component, table component, localization | **Do not exist**; build the page’s dialogs inline with scoped CSS, no new library |

---

## 2. Relevant API operations (generated client, verified)

All operations are on `RagAssistant.Client.Generated.IClient` and accept a
`CancellationToken`. Responses are wrapped in `*ApiResponse` envelopes
(`IsSuccess`, `Value`, `Message`, `Errors`, `StatusCode`).

| Operation | Signature | HTTP | Notes |
|---|---|---|---|
| List | `Task<DocumentDtoPagedResultApiResponse> DocumentsGETAsync(string? search = null, int? page = null, int? pageSize = null, CancellationToken ct = default)` | `GET api/documents` | Envelope value is `DocumentDtoPagedResult` |
| Details | `Task<DocumentDtoApiResponse> DocumentsGET2Async(int id, CancellationToken ct = default)` | `GET api/documents/{id}` | 404 when missing or not owned |
| Upload | `Task<DocumentDtoApiResponse> DocumentsPOSTAsync(FileType? type, string? fileName, string? collectionName, long? sizeInBytes, FileParameter file, CancellationToken ct = default)` | `POST api/documents` (`multipart/form-data`) | Returns **201** on success |
| Update metadata | `Task<DocumentDtoApiResponse> DocumentsPUTAsync(int id, UpdateDocumentRequest? body = null, CancellationToken ct = default)` | `PUT api/documents/{id}` | Full replacement of client-owned metadata |
| Delete | `Task<BooleanApiResponse> DocumentsDELETEAsync(int id, CancellationToken ct = default)` | `DELETE api/documents/{id}` | 409 when cited by chat messages |

### 2.1 Pagination, filtering, sorting

- Pagination is supported: `page` (1-based) and `pageSize`; the response carries `page`,
  `pageSize`, `totalCount`, `totalPages`.
- Backend limits: `page` 1..1,000,000; `pageSize` 1..100; default 20 (`DocumentValidator`).
- Filtering: a single `search` term (max 256 characters), applied server-side.
- **Sorting is not supported** by the contract. The page must not fake client-side sorting of one
  page.

### 2.2 Upload format and validation

- Multipart fields: `Type`, `FileName`, `CollectionName`, `SizeInBytes`, `File` (all required by the
  generated client; `CollectionName` may be an empty string to mean “none”).
- `FileParameter(Stream data, string? fileName, string? contentType)`; the generated client wraps it
  in `StreamContent`, so the browser stream can be forwarded without buffering the whole file.
- Supported types and extensions (backend `DocumentValidator`):

| `FileType` | Value | Allowed extensions |
|---|---|---|
| `pdf` | 1 | `.pdf` |
| `doc` | 2 | `.doc`, `.docx` |
| `xls` | 3 | `.xls`, `.xlsx` |
| `txt` | 4 | `.txt` |
| `csv` | 5 | `.csv` |
| `Unknown` | 0 | rejected |

- File name rules: required, ≤ 256 chars, no path or `\ / : * ? " < > |` characters, not a Windows
  reserved device name, extension must match the type.
- Collection name: optional, ≤ 256 chars, `^[A-Za-z0-9_-]+$`.
- `SizeInBytes` must be > 0 when supplied; the backend overwrites it with the actual content length.
- **No maximum file size is defined by the contract.** The backend’s Kestrel/form limits apply but
  are not part of the API contract, so the UI must not present a size limit as a server rule.

### 2.3 Status values

The backend enum uses Persian identifiers, so NSwag generated numeric members. The numeric values
are the contract:

| Value | Backend name | UI meaning |
|---|---|---|
| 0 | `Unknown` | Unknown |
| 1 | `بارگذاری_شده` | Uploaded (initial state) |
| 2 | `ایندکس_شده` | Indexed |
| 3 | `ناموفق` | Failed |
| 4 | `در_حال_پردازش` | Processing |
| 5 | `پردازش_شده` | Processed |
| 6 | `در_حال_حذف` | Deleting (never returned by read/list endpoints) |

### 2.4 Explicitly unsupported by the generated client

| Capability | Status |
|---|---|
| Download / preview document content | **Unsupported** — no endpoint; `DocumentDto` deliberately excludes bytes |
| File replacement / re-upload for an existing document | **Unsupported** — `PUT` changes metadata only |
| Indexing/processing status endpoint or retry | **Unsupported** — only the `status` field exists |
| Sorting, filtering by type/status/date | **Unsupported** — only `search` |
| Bulk delete / bulk upload | **Unsupported** |
| `api/test/documents*` operations | Test-only endpoints (`TestController`); must not be used |

---

## 3. Request and response DTOs (generated, verbatim shape)

```text
DocumentDto
  int Id
  FileType Type            // enum _0.._5
  FileStatus Status        // enum _0.._6
  string? FileName
  string? CollectionName
  long? SizeInBytes
  DateTimeOffset? CreationDate

DocumentDtoPagedResult
  ICollection<DocumentDto>? Items
  int Page
  int PageSize
  int TotalCount
  int TotalPages

UpdateDocumentRequest
  FileType Type
  string? FileName
  string? CollectionName
  long? SizeInBytes

Envelope<T>: bool IsSuccess, T Value, string? Message, ICollection<string>? Errors, int StatusCode
```

`DocumentDtoApiResponse`, `DocumentDtoPagedResultApiResponse` and `BooleanApiResponse` follow the
same envelope shape. `ApiException` exposes `StatusCode`; `ApiException<TResult>` additionally
exposes the deserialized envelope in `Result`, which lets the Web layer surface the backend’s
validation messages.

---

## 4. Existing document business logic in the Web project

None. There is no document service, component, route, mock, or navigation entry. Nothing to extend;
everything below is new.

---

## 5. Missing functionality

1. A Web-side document service that wraps `IClient`, maps envelopes and exceptions, and never leaks
   exception detail to the UI.
2. A result type carrying success, message, validation errors and HTTP status.
3. Presentation mapping for the numeric `FileType` / `FileStatus` enums (label, badge, description,
   type-from-extension).
4. Client-side validation mirroring the backend metadata rules (file name, collection name,
   extension/type match) so mistakes are caught before an upload.
5. The list page: search, pagination, page size, loading/empty/error states, permission-aware
   actions.
6. Upload, edit-metadata, details and delete-confirmation dialogs.
7. A Documents entry in the navigation.

---

## 6. Proposed page architecture

```
Components/Pages/Documents.razor (+ .razor.css)
    ├── injects IDocumentService, IAuthenticationService, NavigationManager
    ├── owns UI state: search, page, pageSize, dialogs, busy flags, notices
    └── calls the service only; no HTTP in the component

Documents/
    ├── IDocumentService / DocumentService   ← wraps generated IClient, maps errors
    ├── DocumentResult<T>                    ← success/message/errors/statusCode
    ├── DocumentUpload                       ← stream + metadata passed to the service
    ├── DocumentMessages                     ← single place for user-facing strings
    ├── DocumentMetadataValidator            ← mirrors backend rules; shared by upload + edit
    ├── DocumentFormat                       ← size/date formatting
    ├── DocumentStatusInfo / DocumentTypeInfo← numeric enum → presentation
    └── DocumentPermissions                  ← permission string constants
```

Behavioural decisions:

- One page (`/documents`) with modal dialogs for upload, details, edit and delete. No separate
  details route: the list already carries the full `DocumentDto`, and the details dialog refreshes
  from `GET /api/documents/{id}`.
- Search is debounced (350 ms) and resets to page 1.
- Page size options: 10 / 20 / 50 / 100 (the contract maximum).
- Actions are hidden when the token explicitly withholds the matching permission. When the token
  carries no permission claims at all, actions stay visible and the API remains the authority
  (a 403 is surfaced as a clear message). This avoids hiding a working page because of an
  incomplete claim projection.
- Upload derives `FileType` from the extension, shows the detected type, and blocks unsupported
  extensions. The browser file name is used verbatim (read-only) for upload; renaming is an edit
  operation.
- The whole file is never buffered in the Web process: `IBrowserFile.OpenReadStream` is passed to
  `FileParameter` and disposed after the call.
- Delete uses the backend’s 409 message when the document is cited by chat messages.

---

## 7. Files to create or modify

**Create**

- `RagAssistant.Web/Documents/IDocumentService.cs`
- `RagAssistant.Web/Documents/DocumentService.cs`
- `RagAssistant.Web/Documents/DocumentResult.cs`
- `RagAssistant.Web/Documents/DocumentUpload.cs`
- `RagAssistant.Web/Documents/DocumentMessages.cs`
- `RagAssistant.Web/Documents/DocumentMetadataValidator.cs`
- `RagAssistant.Web/Documents/DocumentFormat.cs`
- `RagAssistant.Web/Documents/DocumentStatusInfo.cs`
- `RagAssistant.Web/Documents/DocumentTypeInfo.cs`
- `RagAssistant.Web/Documents/DocumentPermissions.cs`
- `RagAssistant.Web/Components/Pages/Documents.razor`
- `RagAssistant.Web/Components/Pages/Documents.razor.css`
- `RagAssistant.Web.Tests/DocumentMetadataValidatorTests.cs`
- `RagAssistant.Web.Tests/DocumentFormatTests.cs`
- `RagAssistant.Web.Tests/DocumentServiceTests.cs`
- `RagAssistant.Web.Tests/DocumentsPageTests.cs`
- `RagAssistant.Web.Tests/TestSupport/FakeApiClient.cs`
- `RagAssistant.Web/docs/documents-page-assessment.md` (this file)

**Modify**

- `RagAssistant.Web/Program.cs` — register `IDocumentService` as scoped.
- `RagAssistant.Web/Components/_Imports.razor` — `RagAssistant.Web.Documents`, `RagAssistant.Client.Generated`.
- `RagAssistant.Web/Components/Layout/NavMenu.razor` (+ `.razor.css`) — Documents entry and icon.

**Never touch**

- Backend projects, controllers, services, DTOs, database, OpenAPI.
- `RagAssistant.Client/Generated/RagAssistantApiClient.cs` and `nswag.json` (generated output).

---

## 8. Known API limitations

1. No document content download/preview; the page cannot offer “open file”.
2. No sorting or filtering beyond the single `search` term.
3. No indexing-status endpoint and no retry action; the page can only display `status`.
4. No file replacement; editing changes metadata only, so `Type` stays read-only in the edit dialog
   (changing it would break the extension/type rule).
5. No maximum upload size in the contract. The UI applies a browser transport guard
   (`DocumentUploadLimits.MaxBytes`, 100 MB) and says so; it is not presented as a server rule.
6. Multipart uploads cannot be replayed by `AuthenticationHeaderHandler` after a 401 (streaming
   body), so an expired token during upload surfaces as “session expired” rather than a retry.
7. `403` is not declared in the generated operation contracts; it arrives as a plain `ApiException`
   and is mapped by status code.
8. `DocumentDto.CreationDate` is UTC; the UI converts to local time for display.
9. The API is not running in this environment, so the page cannot be verified end-to-end against a
   live backend (see §10).

---

## 9. Security and authorization considerations

- **Server is authoritative.** `[Authorize]` + `[RequirePermission]` on every documents endpoint;
  UI gating is convenience only and is documented as such.
- **No token exposure.** Tokens stay in server memory / protected session storage; the browser never
  calls the API directly.
- **No sensitive storage.** The page stores no document metadata, file content or credentials in
  browser storage.
- **File handling.** The uploaded stream is forwarded and disposed; no temporary file is written by
  the Web project; the file name is validated client-side (defence in depth) and again server-side.
- **Output encoding.** Razor encodes all document-provided text (file and collection names, backend
  messages); no `MarkupString` is used.
- **Error surfaces.** Backend exception detail is never shown; only envelope messages/validation
  errors and mapped status messages.
- **No invented contract.** Only the five generated operations are used; test endpoints are ignored.

---

## 10. Verification plan

1. `dotnet build RagAssistant.Web.slnx` — 0 errors.
2. `dotnet test RagAssistant.Web.slnx` — existing 66 tests plus the new document tests pass.
3. Component render test for `/documents` (empty state, toolbar, permission-aware actions).
4. Service tests for envelope success, 400 validation, 401/403/404/409 mapping, timeout/network.
5. Live API verification is **blocked**: `https://localhost:7189` is not reachable in this
   environment (connection refused), so no end-to-end upload/list/delete check is claimed.
