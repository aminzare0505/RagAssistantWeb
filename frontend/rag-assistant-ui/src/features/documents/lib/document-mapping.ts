import {
  FILE_STATUS,
  FILE_TYPE,
  type DocumentDto,
  type FileStatus,
  type FileType,
} from '@/api/types/documents';
import type { DocumentFileType, DocumentRecord, DocumentStatus } from '../types';

const STATUS_BY_WIRE: Record<number, DocumentStatus> = {
  [FILE_STATUS.uploaded]: 'uploaded',
  [FILE_STATUS.indexed]: 'indexed',
  [FILE_STATUS.failed]: 'failed',
  [FILE_STATUS.processing]: 'processing',
  [FILE_STATUS.processed]: 'processed',
};

const FILE_TYPE_BY_WIRE: Record<number, DocumentFileType> = {
  [FILE_TYPE.pdf]: 'pdf',
  [FILE_TYPE.doc]: 'doc',
  [FILE_TYPE.xls]: 'xls',
  [FILE_TYPE.txt]: 'txt',
  [FILE_TYPE.csv]: 'csv',
};

const WIRE_BY_EXTENSION: Record<string, FileType> = {
  pdf: FILE_TYPE.pdf,
  doc: FILE_TYPE.doc,
  docx: FILE_TYPE.doc,
  xls: FILE_TYPE.xls,
  xlsx: FILE_TYPE.xls,
  txt: FILE_TYPE.txt,
  csv: FILE_TYPE.csv,
};

export function documentStatusFromWire(status: FileStatus): DocumentStatus {
  return STATUS_BY_WIRE[status] ?? 'unknown';
}

export function documentFileTypeFromWire(type: FileType): DocumentFileType {
  return FILE_TYPE_BY_WIRE[type] ?? 'unknown';
}

/** The create endpoint expects the numeric `FileType`; derive it from the name. */
export function fileTypeFromFileName(fileName: string): FileType {
  const extension = fileName.toLowerCase().split('.').pop() ?? '';
  return WIRE_BY_EXTENSION[extension] ?? FILE_TYPE.unknown;
}

export function toDocumentRecord(dto: DocumentDto): DocumentRecord {
  return {
    id: String(dto.id),
    fileName: dto.fileName,
    fileType: documentFileTypeFromWire(dto.type),
    sizeBytes: dto.sizeInBytes ?? 0,
    uploadedAt: dto.creationDate ?? new Date().toISOString(),
    status: documentStatusFromWire(dto.status),
    collectionName: dto.collectionName,
  };
}
