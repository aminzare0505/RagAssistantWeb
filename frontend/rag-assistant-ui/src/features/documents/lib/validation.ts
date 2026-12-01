/**
 * Client-side upload checks are a UX convenience only. The server is
 * authoritative for type and size; the size cap below is a client-side guard
 * so an accidental large file is caught before the request leaves the browser.
 */

export const MAX_UPLOAD_BYTES = 10 * 1024 * 1024;

/** Mirrors the backend `FileType` extensions, including the `.docx`/`.xlsx` aliases. */
export const ACCEPTED_EXTENSIONS = ['pdf', 'doc', 'docx', 'xls', 'xlsx', 'txt', 'csv'] as const;

export const ACCEPT_ATTRIBUTE = ACCEPTED_EXTENSIONS.map((extension) => `.${extension}`).join(',');

export type FileValidationError =
  | 'unsupported-type'
  | 'empty-file'
  | 'too-large'
  | 'duplicate';

export type FileValidationResult =
  | { ok: true }
  | { ok: false; error: FileValidationError };

export interface ExistingFile {
  name: string;
  size: number;
}

function fileKey(name: string, size: number): string {
  return `${name.trim().toLocaleLowerCase()}:${size}`;
}

function extensionOf(fileName: string): string {
  return fileName.toLowerCase().split('.').pop() ?? '';
}

/** First failing rule wins: empty → type → size → duplicate. */
export function validateDocumentFile(
  file: File,
  existing: readonly ExistingFile[],
): FileValidationResult {
  if (file.size === 0) {
    return { ok: false, error: 'empty-file' };
  }

  if (!(ACCEPTED_EXTENSIONS as readonly string[]).includes(extensionOf(file.name))) {
    return { ok: false, error: 'unsupported-type' };
  }

  if (file.size > MAX_UPLOAD_BYTES) {
    return { ok: false, error: 'too-large' };
  }

  const key = fileKey(file.name, file.size);
  if (existing.some((item) => fileKey(item.name, item.size) === key)) {
    return { ok: false, error: 'duplicate' };
  }

  return { ok: true };
}
