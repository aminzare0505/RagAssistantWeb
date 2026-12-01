/**
 * View models for the documents UI.
 *
 * They mirror the wire DTOs in `src/api/types/documents.ts`. Numeric backend
 * ids become strings for UI use, and the enum values map onto readable labels.
 * The backend exposes no per-document processing percentage, so no progress
 * field exists here.
 */

export type DocumentStatus =
  | 'unknown'
  | 'uploaded'
  | 'processing'
  | 'processed'
  | 'indexed'
  | 'failed';

export type DocumentFileType = 'unknown' | 'pdf' | 'doc' | 'xls' | 'txt' | 'csv';

export interface DocumentRecord {
  id: string;
  fileName: string;
  fileType: DocumentFileType;
  sizeBytes: number;
  /** ISO 8601 timestamp. */
  uploadedAt: string;
  status: DocumentStatus;
  collectionName: string | null;
}
