/**
 * Backend-verified wire DTOs for the documents feature.
 *
 * Verified against the running service's OpenAPI document
 * (`https://localhost:7189/swagger/v1/swagger.json`) and the backend source
 * (DocumentsController.cs, RagAssistant.Application.Models.Documents,
 * RagAssistant.Domain.Enums) on 2026-11-29. Route reachability is live-verified;
 * authenticated requests have not been executed from this workspace.
 */

export type FileType = 0 | 1 | 2 | 3 | 4 | 5;

export const FILE_TYPE = {
  unknown: 0,
  pdf: 1,
  doc: 2,
  xls: 3,
  txt: 4,
  csv: 5,
} as const satisfies Record<string, FileType>;

export type FileStatus = 0 | 1 | 2 | 3 | 4 | 5;

export const FILE_STATUS = {
  unknown: 0,
  uploaded: 1,
  indexed: 2,
  failed: 3,
  processing: 4,
  processed: 5,
} as const satisfies Record<string, FileStatus>;

export interface DocumentDto {
  id: number;
  type: FileType;
  status: FileStatus;
  fileName: string;
  collectionName: string | null;
  sizeInBytes: number | null;
  creationDate: string | null;
}

export interface CreateDocumentRequest {
  type: FileType;
  fileName: string | null;
  collectionName: string | null;
  sizeInBytes: number | null;
  file: File | null;
}

export interface UpdateDocumentRequest {
  type: FileType;
  fileName: string | null;
  collectionName: string | null;
  sizeInBytes: number | null;
}

export interface DocumentDtoApiResponse {
  isSuccess: boolean;
  value: DocumentDto | null;
  message: string | null;
  errors: readonly string[] | null;
  statusCode: number;
}

export interface DocumentDtoPagedResult {
  items: readonly DocumentDto[] | null;
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface DocumentDtoPagedResultApiResponse {
  isSuccess: boolean;
  value: DocumentDtoPagedResult | null;
  message: string | null;
  errors: readonly string[] | null;
  statusCode: number;
}

export interface BooleanApiResponse {
  isSuccess: boolean;
  value: boolean | null;
  message: string | null;
  errors: readonly string[] | null;
  statusCode: number;
}
