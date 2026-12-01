import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import type {
  CreateDocumentRequest,
  UpdateDocumentRequest,
} from '@/api/types/documents';

import {
  createDocument,
  deleteDocument,
  getDocument,
  listDocuments,
  updateDocument,
} from '../api/documents-api';
import { toDocumentRecord } from '../lib/document-mapping';
import type { DocumentQuery } from '../lib/query';

export interface DocumentPage {
  items: ReturnType<typeof toDocumentRecord>[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/**
 * Query hook: list documents with search and paging, driven by the URL state.
 * The backend list endpoint supports only `search`, `page`, and `pageSize`, so
 * no client-side filtering or sorting is applied.
 */
export function useDocuments(query: DocumentQuery) {
  return useQuery({
    queryKey: ['documents', query],
    queryFn: () => listDocuments(query.q.trim() || null, query.page, query.size),
    select: (data): DocumentPage => ({
      items: (data?.items ?? []).map(toDocumentRecord),
      page: data?.page ?? query.page,
      pageSize: data?.pageSize ?? query.size,
      totalCount: data?.totalCount ?? 0,
      totalPages: data?.totalPages ?? 0,
    }),
    staleTime: 30_000,
  });
}

/** Query hook: get a single document by id. */
export function useDocument(id: string) {
  return useQuery({
    queryKey: ['document', id],
    queryFn: () => getDocument(Number(id)),
    enabled: id.length > 0,
    staleTime: 30_000,
    select: (data) => (data ? toDocumentRecord(data) : null),
  });
}

/** Mutation hook: upload a new document. */
export function useCreateDocument() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: CreateDocumentRequest & { file: File }) => createDocument(request),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ['documents'] });
    },
  });
}

/** Mutation hook: update a document's metadata. No file is sent. */
export function useUpdateDocument() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, request }: { id: string; request: UpdateDocumentRequest }) =>
      updateDocument(Number(id), request),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ['documents'] });
      void queryClient.invalidateQueries({ queryKey: ['document'] });
    },
  });
}

/** Mutation hook: delete a document by id. */
export function useDeleteDocument() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => deleteDocument(Number(id)),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ['documents'] });
    },
  });
}
