import { describe, expect, it } from 'vitest';

import { MAX_UPLOAD_BYTES, validateDocumentFile } from './validation';

function file(name: string, size = 1024, type = ''): File {
  return new File([new Uint8Array(size)], name, { type });
}

function withSize(target: File, size: number): File {
  Object.defineProperty(target, 'size', { value: size });
  return target;
}

describe('validateDocumentFile', () => {
  it.each(['report.pdf', 'report.doc', 'report.docx', 'sheet.xls', 'sheet.xlsx', 'notes.txt', 'data.csv'])(
    'accepts a supported extension (%s)',
    (name) => {
      expect(validateDocumentFile(file(name), [])).toEqual({ ok: true });
    },
  );

  it('accepts an uppercase extension', () => {
    expect(validateDocumentFile(file('REPORT.PDF'), [])).toEqual({ ok: true });
  });

  it('rejects an unsupported extension', () => {
    expect(validateDocumentFile(file('photo.png', 1024, 'image/png'), [])).toEqual({
      ok: false,
      error: 'unsupported-type',
    });
  });

  it('rejects a file without an extension', () => {
    expect(validateDocumentFile(file('no-extension'), [])).toEqual({
      ok: false,
      error: 'unsupported-type',
    });
  });

  it('rejects an empty file before checking its type', () => {
    expect(validateDocumentFile(file('empty.pdf', 0), [])).toEqual({
      ok: false,
      error: 'empty-file',
    });
  });

  it('rejects a file above the size limit', () => {
    const large = withSize(file('big.pdf'), MAX_UPLOAD_BYTES + 1);
    expect(validateDocumentFile(large, [])).toEqual({ ok: false, error: 'too-large' });
  });

  it('rejects a duplicate of an existing document case-insensitively', () => {
    const duplicate = file('Security-Policy.PDF', 845_120);
    expect(
      validateDocumentFile(duplicate, [{ name: 'security-policy.pdf', size: 845_120 }]),
    ).toEqual({ ok: false, error: 'duplicate' });
  });
});
