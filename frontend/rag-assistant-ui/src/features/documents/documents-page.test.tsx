import { fireEvent, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';

import { en } from '@/i18n/en';
import { fa } from '@/i18n/fa';
import { apiEnvelope, jsonResponse } from '@/test/api';
import { renderApp } from '@/test/render-app';

const DOCUMENTS = [
  { id: 11, fileName: 'نصب و راه‌اندازی.pdf', status: 4, sizeInBytes: 6_291_456, creationDate: '2026-11-16T12:00:00.000Z', type: 1, collectionName: null },
  { id: 10, fileName: 'product-roadmap-q1.pdf', status: 1, sizeInBytes: 1_887_436, creationDate: '2026-11-14T08:05:00.000Z', type: 1, collectionName: null },
  { id: 9, fileName: 'incident-response-playbook.pdf', status: 1, sizeInBytes: 3_145_728, creationDate: '2026-11-12T15:25:00.000Z', type: 1, collectionName: null },
  { id: 8, fileName: 'صورت‌جلسه جلسه طراحی.pdf', status: 2, sizeInBytes: 184_320, creationDate: '2026-11-09T10:40:00.000Z', type: 1, collectionName: null },
  { id: 7, fileName: 'training-manual-v3.pdf', status: 5, sizeInBytes: 4_612_096, creationDate: '2026-11-06T13:10:00.000Z', type: 1, collectionName: null },
  { id: 6, fileName: 'data-retention-guidelines.pdf', status: 5, sizeInBytes: 2_973_696, creationDate: '2026-11-02T07:55:00.000Z', type: 1, collectionName: null },
  { id: 5, fileName: 'گزارش عملکرد سه‌ماهه.pdf', status: 4, sizeInBytes: 1_204_224, creationDate: '2026-10-28T16:30:00.000Z', type: 1, collectionName: null },
  { id: 4, fileName: 'rag-assistant-architecture-and-deployment-runbook-2026-final.pdf', status: 2, sizeInBytes: 9_331_456, creationDate: '2026-10-24T09:15:00.000Z', type: 1, collectionName: null },
  { id: 3, fileName: 'API integration notes.pdf', status: 3, sizeInBytes: 512_900, creationDate: '2026-10-21T14:42:00.000Z', type: 1, collectionName: null },
  { id: 2, fileName: 'security-policy.pdf', status: 2, sizeInBytes: 845_120, creationDate: '2026-10-18T11:05:00.000Z', type: 1, collectionName: null },
  { id: 1, fileName: 'راهنمای استقرار.pdf', status: 2, sizeInBytes: 2_412_345, creationDate: '2026-10-14T08:20:00.000Z', type: 1, collectionName: null },
];

/** The backend pages server-side, so the stub slices like a real endpoint. */
function pagedResponse(
  items: typeof DOCUMENTS,
  page: number,
  pageSize: number,
  search: string | null,
) {
  let filtered = [...items];
  if (search) {
    const term = search.toLocaleLowerCase();
    filtered = filtered.filter((document) => document.fileName.toLocaleLowerCase().includes(term));
  }
  const totalCount = filtered.length;
  const totalPages = Math.ceil(totalCount / pageSize);
  const start = (page - 1) * pageSize;

  return {
    items: filtered.slice(start, start + pageSize),
    page,
    pageSize,
    totalCount,
    totalPages,
  };
}

function listRequest(url: string, items = DOCUMENTS) {
  const urlObj = new URL(url, 'http://localhost');
  const page = Number.parseInt(urlObj.searchParams.get('page') ?? '1', 10);
  const pageSize = Number.parseInt(urlObj.searchParams.get('pageSize') ?? '6', 10);
  const search = urlObj.searchParams.get('search') || null;
  return jsonResponse(apiEnvelope(pagedResponse(items, page, pageSize, search)));
}

function makeFetchMock(items = DOCUMENTS) {
  return vi.fn((url: string) => Promise.resolve(listRequest(url, items)));
}

function documentList(): HTMLElement {
  return screen.getByRole('list', { name: fa.documents.listTitle });
}

async function renderDocuments(
  initialPath = '/documents',
  fetchMock: (url: string, init?: RequestInit) => Promise<Response> = makeFetchMock(),
) {
  vi.stubGlobal('fetch', fetchMock);
  const view = renderApp({ initialPath });
  await screen.findByRole('heading', { level: 1, name: fa.nav.documents });
  await waitFor(() => {
    expect(
      screen.queryByRole('status', { name: fa.documents.loadingLabel }),
    ).not.toBeInTheDocument();
  });
  return view;
}

beforeEach(() => {
  vi.unstubAllGlobals();
});

describe('documents page', () => {
  it('shows the first page of documents from the API', async () => {
    const fetchMock = makeFetchMock();
    await renderDocuments('/documents', fetchMock);

    expect(within(documentList()).getAllByRole('listitem')).toHaveLength(6);
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/documents?search=&page=1&pageSize=6',
      expect.objectContaining({ method: 'GET' }),
    );
  });

  it('renders LTR file names and status text next to an icon', async () => {
    await renderDocuments();

    const link = screen.getByRole('link', {
      name: `${fa.documents.viewDetails}: نصب و راه‌اندازی.pdf`,
    });
    expect(link.querySelector('span')).toHaveAttribute('dir', 'ltr');

    const statusBadge = screen.getAllByText(fa.documents.status.processing)[0]!;
    expect(statusBadge.closest('span')?.querySelector('svg')).not.toBeNull();
  });

  it('searches file names and records the term in the URL', async () => {
    const user = userEvent.setup();
    const { router } = await renderDocuments();

    await user.type(screen.getByLabelText(fa.documents.searchLabel), 'security');

    await waitFor(() => {
      expect(within(documentList()).getAllByRole('listitem')).toHaveLength(1);
    });
    expect(router.state.location.search).toContain('q=security');
  });

  it('pages forward and back through the URL', async () => {
    const user = userEvent.setup();
    const { router } = await renderDocuments();

    await user.click(screen.getByRole('button', { name: fa.documents.nextPage }));

    expect(router.state.location.search).toContain('page=2');
    expect(within(documentList()).getAllByRole('listitem')).toHaveLength(5);
    expect(screen.getByText(fa.documents.pageIndicator('۲', '۲'))).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: fa.documents.previousPage }));
    expect(within(documentList()).getAllByRole('listitem')).toHaveLength(6);
  });

  it('restores the search from the initial URL', async () => {
    await renderDocuments('/documents?q=security');

    expect(within(documentList()).getAllByRole('listitem')).toHaveLength(1);
    expect(screen.getByLabelText(fa.documents.searchLabel)).toHaveValue('security');
  });

  it('shows a filtered-empty state and clears the search', async () => {
    const user = userEvent.setup();
    await renderDocuments();

    await user.type(screen.getByLabelText(fa.documents.searchLabel), 'zzzz');

    expect(screen.getByText(fa.documents.filteredEmptyTitle)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: fa.documents.clearFilters }));

    expect(within(documentList()).getAllByRole('listitem')).toHaveLength(6);
  });

  it('shows the empty state when the API returns no documents', async () => {
    await renderDocuments('/documents', makeFetchMock([]));

    expect(screen.getByText(fa.documents.emptyTitle)).toBeInTheDocument();
    expect(screen.getByText(fa.documents.emptyDescription)).toBeInTheDocument();
  });

  it('shows the error state and retries', async () => {
    const user = userEvent.setup();
    let callCount = 0;
    const fetchMock = vi.fn((url: string) => {
      callCount += 1;
      if (callCount === 1) {
        return Promise.resolve(
          new Response(JSON.stringify(apiEnvelope(null)), {
            status: 500,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      return Promise.resolve(listRequest(url));
    });
    await renderDocuments('/documents', fetchMock);

    expect(screen.getByText(fa.documents.errorTitle)).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: fa.documents.errorRetry }));
    expect(within(documentList()).getAllByRole('listitem')).toHaveLength(6);
  });

  it('asks for confirmation before deleting a document', async () => {
    const user = userEvent.setup();
    const deletedIds = new Set<number>();
    const fetchMock = vi.fn((url: string, init?: RequestInit) => {
      if (init?.method === 'DELETE') {
        const urlObj = new URL(url, 'http://localhost');
        deletedIds.add(Number.parseInt(urlObj.pathname.split('/').pop() ?? '0', 10));
        return Promise.resolve(jsonResponse(apiEnvelope(true)));
      }
      return Promise.resolve(
        listRequest(url, DOCUMENTS.filter((document) => !deletedIds.has(document.id))),
      );
    });
    await renderDocuments('/documents', fetchMock);

    const deleteButton = `${fa.documents.deleteDocument}: نصب و راه‌اندازی.pdf`;

    await user.click(screen.getByRole('button', { name: deleteButton }));
    const dialog = screen.getByRole('dialog');
    await user.click(
      within(dialog).getByRole('button', { name: fa.documents.deleteConfirm }),
    );

    expect(
      screen.queryByRole('link', {
        name: `${fa.documents.viewDetails}: نصب و راه‌اندازی.pdf`,
      }),
    ).not.toBeInTheDocument();
  });

  it('disables retry processing and explains why', async () => {
    await renderDocuments();

    const retry = screen.getByRole('button', {
      name: `${fa.documents.retryProcessing}: نصب و راه‌اندازی.pdf`,
    });

    expect(retry).toBeDisabled();
    expect(retry).toHaveAttribute('title', fa.documents.retryUnavailable);
    expect(retry).toHaveAttribute('aria-describedby');
  });

  it('uploads a file as multipart with the derived file type', async () => {
    const posted: Array<{ type: string | null; fileName: string | null; file: File | null }> = [];
    const fetchMock = vi.fn((url: string, init?: RequestInit) => {
      const urlObj = new URL(url, 'http://localhost');
      if (urlObj.pathname === '/api/documents' && init?.method === 'POST') {
        const body = init.body as FormData;
        const type = body.get('Type');
        const fileName = body.get('FileName');
        posted.push({
          type: typeof type === 'string' ? type : null,
          fileName: typeof fileName === 'string' ? fileName : null,
          file: body.get('File') as File,
        });
        return Promise.resolve(
          jsonResponse(
            apiEnvelope({
              id: 20,
              type: 2,
              status: 1,
              fileName: 'report.docx',
              collectionName: null,
              sizeInBytes: 10,
              creationDate: '2026-11-29T10:00:00.000Z',
            }),
          ),
        );
      }
      return Promise.resolve(listRequest(url));
    });
    await renderDocuments('/documents', fetchMock);

    const file = new File([new Uint8Array(10)], 'report.docx');
    const input = screen.getByLabelText(fa.documents.chooseFiles);
    fireEvent.change(input, { target: { files: [file] } });

    await waitFor(() => {
      expect(posted).toHaveLength(1);
    });
    expect(posted[0]?.type).toBe('2');
    expect(posted[0]?.fileName).toBe('report.docx');
    expect(posted[0]?.file?.name).toBe('report.docx');
    expect(screen.queryByText(fa.documents.uploadRejectedTitle)).not.toBeInTheDocument();
  });

  it('lists rejected files without sending them', async () => {
    const postCalls: string[] = [];
    const fetchMock = vi.fn((url: string, init?: RequestInit) => {
      if (init?.method === 'POST') {
        postCalls.push(url);
      }
      return Promise.resolve(listRequest(url));
    });
    await renderDocuments('/documents', fetchMock);

    const file = new File([new Uint8Array(10)], 'photo.png', { type: 'image/png' });
    fireEvent.change(screen.getByLabelText(fa.documents.chooseFiles), {
      target: { files: [file] },
    });

    expect(await screen.findByText(fa.documents.uploadRejectedTitle)).toBeInTheDocument();
    expect(
      screen.getByText(`photo.png: ${fa.documents.validation.unsupportedType}`),
    ).toBeInTheDocument();
    expect(postCalls).toHaveLength(0);
  });

  it('renders English copy in English mode', async () => {
    localStorage.setItem('language', 'en');
    vi.stubGlobal('fetch', makeFetchMock());
    renderApp({ initialPath: '/documents' });
    await screen.findByRole('heading', { level: 1, name: en.nav.documents });
    expect(screen.getByLabelText(en.documents.searchLabel)).toBeInTheDocument();
  });
});
