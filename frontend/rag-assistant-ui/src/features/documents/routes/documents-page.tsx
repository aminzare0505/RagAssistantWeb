import { FileText, SearchX } from 'lucide-react';
import { useCallback, useMemo, useState } from 'react';

import { EmptyState } from '@/components/shared/empty-state';
import { ErrorState } from '@/components/shared/error-state';
import { Button } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { useLanguage } from '@/i18n/use-language';

import { DocumentDeleteDialog } from '../components/document-delete-dialog';
import { DocumentList } from '../components/document-list';
import { DocumentPagination } from '../components/document-pagination';
import { DocumentToolbar } from '../components/document-toolbar';
import { DocumentUpload } from '../components/document-upload';
import { DocumentsLoading } from '../components/documents-loading';
import { useDocumentsQuery } from '../hooks/use-documents-query';
import { useDocuments, useCreateDocument, useDeleteDocument } from '../hooks/use-documents';
import { fileTypeFromFileName } from '../lib/document-mapping';
import { hasActiveFilters } from '../lib/query';
import { validateDocumentFile, type FileValidationError } from '../lib/validation';
import type { DocumentRecord } from '../types';

const VALIDATION_KEYS: Record<
  FileValidationError,
  'unsupportedType' | 'emptyFile' | 'tooLarge' | 'duplicate'
> = {
  'unsupported-type': 'unsupportedType',
  'empty-file': 'emptyFile',
  'too-large': 'tooLarge',
  duplicate: 'duplicate',
};

export function DocumentsPage() {
  const { t } = useLanguage();
  const documentsQuery = useDocumentsQuery();
  const query = documentsQuery.query;

  const listQuery = useDocuments(query);
  const createDocument = useCreateDocument();
  const deleteDocument = useDeleteDocument();

  const [pendingDelete, setPendingDelete] = useState<DocumentRecord | null>(null);
  const [announcement, setAnnouncement] = useState('');
  const [uploadErrors, setUploadErrors] = useState<string[]>([]);

  const { data: pagedResult, isLoading, error, refetch } = listQuery;
  const items = useMemo<DocumentRecord[]>(
    () => [...(pagedResult?.items ?? [])],
    [pagedResult],
  );
  const total = pagedResult?.totalCount ?? 0;
  const totalPages = pagedResult?.totalPages ?? 0;

  const handleUpload = useCallback(
    async (files: File[]) => {
      const existing = items.map((document) => ({
        name: document.fileName,
        size: document.sizeBytes,
      }));
      const accepted: File[] = [];
      const rejected: string[] = [];

      for (const file of files) {
        const result = validateDocumentFile(file, [
          ...existing,
          ...accepted.map((acceptedFile) => ({
            name: acceptedFile.name,
            size: acceptedFile.size,
          })),
        ]);
        if (result.ok) {
          accepted.push(file);
        } else {
          rejected.push(`${file.name}: ${t.documents.validation[VALIDATION_KEYS[result.error]]}`);
        }
      }

      setUploadErrors(rejected);

      let failed = false;
      for (const file of accepted) {
        try {
          await createDocument.mutateAsync({
            type: fileTypeFromFileName(file.name),
            fileName: file.name,
            collectionName: null,
            sizeInBytes: file.size,
            file,
          });
        } catch {
          failed = true;
        }
      }
      if (failed) {
        setUploadErrors((current) => [...current, t.documents.uploadFailed]);
      }
      void refetch();
    },
    [createDocument, items, refetch, t],
  );

  const handleDelete = useCallback(
    (document: DocumentRecord) => {
      deleteDocument.mutate(document.id, {
        onSettled: () => {
          void refetch();
          setAnnouncement(t.documents.deletedAnnouncement(document.fileName));
        },
      });
    },
    [deleteDocument, refetch, t],
  );

  if (error) {
    return (
      <div className="space-y-4">
        <h1 className="text-xl font-semibold tracking-tight">{t.nav.documents}</h1>
        <ErrorState
          title={t.documents.errorTitle}
          description={t.documents.errorDescription}
          action={
            <Button type="button" variant="outline" size="sm" onClick={() => void refetch()}>
              {t.documents.errorRetry}
            </Button>
          }
        />
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <h1 className="text-xl font-semibold tracking-tight">{t.nav.documents}</h1>

      <DocumentUpload
        onUpload={(files) => {
          void handleUpload(files);
        }}
        isUploading={createDocument.isPending}
      />

      {uploadErrors.length > 0 ? (
        <div
          role="alert"
          className="rounded-xl border border-destructive/40 bg-destructive/5 p-4 text-sm"
        >
          <p className="font-medium">{t.documents.uploadRejectedTitle}</p>
          <ul className="mt-2 list-disc space-y-1 ps-5 text-muted-foreground">
            {uploadErrors.map((message) => (
              <li key={message}>{message}</li>
            ))}
          </ul>
        </div>
      ) : null}

      <Card>
        <DocumentToolbar
          query={query}
          total={total}
          onSearchChange={documentsQuery.setSearch}
          onPageSizeChange={documentsQuery.setPageSize}
        />

        <div className="border-t">
          {isLoading ? (
            <DocumentsLoading />
          ) : items.length === 0 ? (
            <div className="p-4">
              {hasActiveFilters(query) ? (
                <EmptyState
                  icon={SearchX}
                  title={t.documents.filteredEmptyTitle}
                  description={t.documents.filteredEmptyDescription}
                  action={
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={documentsQuery.clearFilters}
                    >
                      {t.documents.clearFilters}
                    </Button>
                  }
                />
              ) : (
                <EmptyState
                  icon={FileText}
                  title={t.documents.emptyTitle}
                  description={t.documents.emptyDescription}
                />
              )}
            </div>
          ) : (
            <DocumentList documents={items} onRequestDelete={setPendingDelete} />
          )}
        </div>

        {totalPages > 0 ? (
          <DocumentPagination
            page={query.page}
            totalPages={totalPages}
            onPageChange={documentsQuery.setPage}
          />
        ) : null}
      </Card>

      <p role="status" aria-live="polite" className="sr-only">
        {announcement}
      </p>

      <DocumentDeleteDialog
        document={pendingDelete}
        onOpenChange={(open) => {
          if (!open) {
            setPendingDelete(null);
          }
        }}
        onConfirm={(document) => {
          handleDelete(document);
          setPendingDelete(null);
        }}
      />
    </div>
  );
}
