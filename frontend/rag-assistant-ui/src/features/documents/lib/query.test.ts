import { describe, expect, it } from 'vitest';

import {
  DEFAULT_DOCUMENT_QUERY,
  hasActiveFilters,
  parseDocumentQuery,
  toDocumentSearchParams,
} from './query';

describe('parseDocumentQuery', () => {
  it('returns defaults for empty parameters', () => {
    expect(parseDocumentQuery(new URLSearchParams())).toEqual(DEFAULT_DOCUMENT_QUERY);
  });

  it('falls back on malformed values', () => {
    const parsed = parseDocumentQuery(
      new URLSearchParams({ page: '0', size: '7' }),
    );

    expect(parsed.page).toBe(1);
    expect(parsed.size).toBe(6);
  });

  it('reads valid values', () => {
    const parsed = parseDocumentQuery(
      new URLSearchParams({ q: ' report ', page: '3', size: '12' }),
    );

    expect(parsed).toEqual({ q: ' report ', page: 3, size: 12 });
  });
});

describe('toDocumentSearchParams', () => {
  it('omits every default so the clean list lives at /documents', () => {
    expect(toDocumentSearchParams(DEFAULT_DOCUMENT_QUERY).toString()).toBe('');
  });

  it('serializes search and pagination', () => {
    const params = toDocumentSearchParams({ q: 'policy', page: 2, size: 24 });

    expect(params.get('q')).toBe('policy');
    expect(params.get('page')).toBe('2');
    expect(params.get('size')).toBe('24');
  });

  it('trims a whitespace-only search to nothing', () => {
    expect(toDocumentSearchParams({ q: '   ', page: 1, size: 6 }).toString()).toBe('');
  });
});

describe('hasActiveFilters', () => {
  it('ignores whitespace-only search text', () => {
    expect(hasActiveFilters({ q: '   ', page: 1, size: 6 })).toBe(false);
    expect(hasActiveFilters({ q: 'policy', page: 1, size: 6 })).toBe(true);
  });
});
