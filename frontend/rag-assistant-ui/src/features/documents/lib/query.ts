/**
 * The documents list endpoint supports only `search`, `page`, and `pageSize`,
 * so the URL state carries exactly those three values.
 */

export const DOCUMENT_PAGE_SIZES = [6, 12, 24] as const;

export const DEFAULT_PAGE_SIZE = 6;

export interface DocumentQuery {
  q: string;
  page: number;
  size: number;
}

export const DEFAULT_DOCUMENT_QUERY: DocumentQuery = {
  q: '',
  page: 1,
  size: DEFAULT_PAGE_SIZE,
};

function parsePositiveInt(value: string | null, fallback: number): number {
  if (value === null || !/^\d+$/.test(value)) {
    return fallback;
  }
  const parsed = Number.parseInt(value, 10);
  return parsed >= 1 ? parsed : fallback;
}

function parsePageSize(value: string | null): number {
  const parsed = parsePositiveInt(value, DEFAULT_PAGE_SIZE);
  return (DOCUMENT_PAGE_SIZES as readonly number[]).includes(parsed)
    ? parsed
    : DEFAULT_PAGE_SIZE;
}

export function parseDocumentQuery(params: URLSearchParams): DocumentQuery {
  return {
    q: params.get('q') ?? '',
    page: parsePositiveInt(params.get('page'), 1),
    size: parsePageSize(params.get('size')),
  };
}

/** Defaults are omitted so a clean list lives at `/documents`. */
export function toDocumentSearchParams(query: DocumentQuery): URLSearchParams {
  const params = new URLSearchParams();
  const search = query.q.trim();
  if (search) {
    params.set('q', search);
  }
  if (query.page > 1) {
    params.set('page', String(query.page));
  }
  if (query.size !== DEFAULT_PAGE_SIZE) {
    params.set('size', String(query.size));
  }
  return params;
}

export function hasActiveFilters(query: DocumentQuery): boolean {
  return query.q.trim() !== '';
}
