import { describe, expect, it } from 'vitest';

import type { DocumentDto } from '@/api/types/documents';

import { fileTypeFromFileName, toDocumentRecord } from './document-mapping';

describe('fileTypeFromFileName', () => {
  it.each([
    ['report.pdf', 1],
    ['report.doc', 2],
    ['report.docx', 2],
    ['sheet.xls', 3],
    ['sheet.xlsx', 3],
    ['notes.txt', 4],
    ['data.csv', 5],
  ])('maps %s to FileType %i', (name, expected) => {
    expect(fileTypeFromFileName(name)).toBe(expected);
  });

  it('is case-insensitive and falls back to Unknown', () => {
    expect(fileTypeFromFileName('REPORT.PDF')).toBe(1);
    expect(fileTypeFromFileName('archive.zip')).toBe(0);
    expect(fileTypeFromFileName('no-extension')).toBe(0);
  });
});

describe('toDocumentRecord', () => {
  it('maps the wire DTO onto the view model', () => {
    const dto: DocumentDto = {
      id: 7,
      type: 1,
      status: 2,
      fileName: 'guide.pdf',
      collectionName: 'guide_20261129',
      sizeInBytes: 1024,
      creationDate: '2026-11-29T08:00:00.000Z',
    };

    expect(toDocumentRecord(dto)).toEqual({
      id: '7',
      fileName: 'guide.pdf',
      fileType: 'pdf',
      sizeBytes: 1024,
      uploadedAt: '2026-11-29T08:00:00.000Z',
      status: 'indexed',
      collectionName: 'guide_20261129',
    });
  });

  it('falls back for unknown enum values and missing metadata', () => {
    const dto = {
      id: 1,
      type: 0,
      status: 0,
      fileName: 'mystery',
      collectionName: null,
      sizeInBytes: null,
      creationDate: null,
    } as unknown as DocumentDto;

    const record = toDocumentRecord(dto);
    expect(record.fileType).toBe('unknown');
    expect(record.status).toBe('unknown');
    expect(record.sizeBytes).toBe(0);
    expect(record.collectionName).toBeNull();
    expect(record.uploadedAt).not.toBe('');
  });
});
