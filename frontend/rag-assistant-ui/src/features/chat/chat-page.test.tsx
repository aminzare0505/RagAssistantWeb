import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';

import type { ChatConversationDto, ChatDetailsDto } from '@/api/types/chat';
import { en } from '@/i18n/en';
import { fa } from '@/i18n/fa';
import { apiEnvelope, jsonResponse, type FetchMock } from '@/test/api';
import { renderApp } from '@/test/render-app';

import { formatNumber } from './lib/format';

function stubClipboard() {
  const writeText = vi.fn<(text: string) => Promise<void>>().mockResolvedValue(undefined);
  Object.defineProperty(navigator, 'clipboard', {
    configurable: true,
    value: { writeText },
  });
  return writeText;
}

function conversation(id: number, title: string, updatedAt: string): ChatConversationDto {
  return { id, userId: 1, title, createdAt: updatedAt, updatedAt, isDeleted: false };
}

const CONVERSATIONS: ChatConversationDto[] = [
  conversation(1, 'فراخوانی API', '2026-11-16T12:00:00.000Z'),
  conversation(2, 'پرسش دربارهٔ راهنمای استقرار', '2026-11-15T10:00:00.000Z'),
];

const CONVERSATION_1_DETAILS: ChatDetailsDto = {
  conversation: conversation(1, 'فراخوانی API', '2026-11-16T12:00:00.000Z'),
  messages: [
    {
      message: {
        id: 1,
        conversationId: 1,
        role: 1,
        content: 'سوالی درباره استقرار',
        sequence: 1,
        model: null,
        promptTokens: null,
        completionTokens: null,
        totalTokens: null,
        createdAt: '2026-11-16T12:00:00.000Z',
      },
      sources: [],
    },
    {
      message: {
        id: 2,
        conversationId: 1,
        role: 3,
        content: 'سه نکتهٔ کلیدی درباره استقرار:',
        sequence: 2,
        model: null,
        promptTokens: null,
        completionTokens: null,
        totalTokens: null,
        createdAt: '2026-11-16T12:00:01.000Z',
      },
      sources: [
        { id: 1, messageId: 2, documentId: 4, chunkId: null, pageNumber: 8, score: 0.82 },
      ],
    },
  ],
  page: 1,
  pageSize: 50,
  totalMessages: 2,
};

function pagedConversations(items: ChatConversationDto[]) {
  return apiEnvelope({
    items,
    page: 1,
    pageSize: 20,
    totalCount: items.length,
    totalPages: items.length > 0 ? 1 : 0,
  });
}

interface ChatMockState {
  conversations: ChatConversationDto[];
  details: Record<number, ChatDetailsDto>;
}

interface ChatMockOptions {
  /** Returns the response for the stream request; defaults to a complete reply. */
  stream?: () => Response;
  onStream?: () => void;
  detailsStatus?: number;
}

/** Routes each chat request to the endpoint the page actually calls. */
function makeChatFetchMock(state: ChatMockState, options: ChatMockOptions = {}): FetchMock {
  return vi.fn((url: string): Promise<Response> => {
    const { pathname } = new URL(url, 'http://localhost');

    if (pathname === '/api/Chat') {
      return Promise.resolve(jsonResponse(pagedConversations(state.conversations)));
    }

    if (pathname === '/api/Chat/stream') {
      options.onStream?.();
      return Promise.resolve(options.stream?.() ?? createSseResponse(['پاسخ سرور']));
    }

    const detailsMatch = /^\/api\/Chat\/(\d+)$/.exec(pathname);
    if (detailsMatch) {
      if (options.detailsStatus) {
        return Promise.resolve(
          new Response(JSON.stringify(apiEnvelope(null)), {
            status: options.detailsStatus,
            headers: { 'Content-Type': 'application/json' },
          }),
        );
      }
      const id = Number(detailsMatch[1]);
      const details = state.details[id];
      return Promise.resolve(
        details ? jsonResponse(apiEnvelope(details)) : new Response(null, { status: 404 }),
      );
    }

    return Promise.resolve(new Response(null, { status: 404 }));
  });
}

function createSseResponse(chunks: string[]): Response {
  const encoder = new TextEncoder();
  const stream = new ReadableStream({
    start(controller) {
      for (const chunk of chunks) {
        controller.enqueue(encoder.encode(`data: ${JSON.stringify(chunk)}\n\n`));
      }
      controller.enqueue(encoder.encode('data: [DONE]\n\n'));
      controller.close();
    },
  });
  return new Response(stream, {
    status: 200,
    headers: { 'Content-Type': 'text/event-stream; charset=utf-8' },
  });
}

/** A stream the test drives frame by frame, so the generating state is observable. */
function deferredStream() {
  const encoder = new TextEncoder();
  let controller: ReadableStreamDefaultController<Uint8Array> | null = null;
  const response = new Response(
    new ReadableStream<Uint8Array>({
      start(streamController) {
        controller = streamController;
      },
    }),
    { status: 200, headers: { 'Content-Type': 'text/event-stream; charset=utf-8' } },
  );

  return {
    response,
    push(text: string) {
      controller?.enqueue(encoder.encode(`data: ${JSON.stringify(text)}\n\n`));
    },
    close() {
      controller?.enqueue(encoder.encode('data: [DONE]\n\n'));
      controller?.close();
      controller = null;
    },
  };
}

async function renderChat(fetchMock: FetchMock, initialPath = '/chat') {
  vi.stubGlobal('fetch', fetchMock);
  const view = renderApp({ initialPath });
  await screen.findByRole('heading', { level: 1, name: fa.nav.chat });
  return view;
}

afterEach(() => {
  Reflect.deleteProperty(navigator, 'clipboard');
  vi.unstubAllGlobals();
});

describe('chat page', () => {
  it('renders the conversation history from the API', async () => {
    const fetchMock = makeChatFetchMock({ conversations: CONVERSATIONS, details: {} });
    await renderChat(fetchMock);

    expect(screen.getByRole('heading', { name: fa.chat.historyTitle })).toBeInTheDocument();
    expect(await screen.findByRole('button', { name: /^فراخوانی API/ })).toBeInTheDocument();
    expect(
      screen.getByRole('button', { name: /^پرسش دربارهٔ راهنمای استقرار/ }),
    ).toBeInTheDocument();
  });

  it('opens a conversation from the history and renders its messages', async () => {
    const user = userEvent.setup();
    const fetchMock = makeChatFetchMock({
      conversations: CONVERSATIONS,
      details: { 1: CONVERSATION_1_DETAILS },
    });
    const { router } = await renderChat(fetchMock);

    await user.click(await screen.findByRole('button', { name: /^فراخوانی API/ }));

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/chat/1');
    });
    expect(await screen.findByText('سوالی درباره استقرار')).toBeInTheDocument();
    expect(screen.getByText('سه نکتهٔ کلیدی درباره استقرار:')).toBeInTheDocument();
    expect(screen.getAllByText(fa.chat.userRole).length).toBeGreaterThan(0);
    expect(screen.getAllByText(fa.chat.assistantRole).length).toBeGreaterThan(0);
  });

  it('renders back-end sources without inventing a document name', async () => {
    const user = userEvent.setup();
    const fetchMock = makeChatFetchMock({
      conversations: CONVERSATIONS,
      details: { 1: CONVERSATION_1_DETAILS },
    });
    await renderChat(fetchMock, '/chat/1');

    const toggle = await screen.findByRole('button', { name: new RegExp(fa.chat.sourcesTitle) });
    await user.click(toggle);

    expect(
      screen.getByText(fa.chat.sourceDocument.replace('{id}', formatNumber(4, 'fa'))),
    ).toBeInTheDocument();
  });

  it('copies a message through the clipboard API', async () => {
    const user = userEvent.setup();
    const fetchMock = makeChatFetchMock({
      conversations: CONVERSATIONS,
      details: { 1: CONVERSATION_1_DETAILS },
    });
    await renderChat(fetchMock, '/chat/1');
    const writeText = stubClipboard();

    const [copyButton] = await screen.findAllByRole('button', { name: fa.chat.copyMessage });
    if (!copyButton) {
      throw new Error('Expected at least one copy button');
    }
    await user.click(copyButton);

    await waitFor(() => {
      expect(screen.getAllByRole('button', { name: fa.chat.copied }).length).toBeGreaterThan(0);
    });
    expect(writeText).toHaveBeenCalledTimes(1);
  });

  it('sends on Enter, streams the reply, and shows the generating state', async () => {
    const user = userEvent.setup();
    const stream = deferredStream();
    const fetchMock = makeChatFetchMock(
      { conversations: [], details: {} },
      { stream: () => stream.response },
    );
    const { router } = await renderChat(fetchMock);

    const textarea = screen.getByRole('textbox', { name: fa.chat.composerLabel });
    await user.type(textarea, 'یک پرسش تازه');
    await user.keyboard('{Enter}');

    expect(screen.getByText('یک پرسش تازه')).toBeInTheDocument();
    expect(textarea).toHaveValue('');
    expect(screen.getByRole('button', { name: fa.chat.stop })).toBeInTheDocument();

    stream.push('پاسخ سرور');
    stream.close();

    await waitFor(() => {
      expect(screen.queryByRole('button', { name: fa.chat.stop })).toBeNull();
    });
    expect(router.state.location.pathname).toBe('/chat');
  });

  it('creates a new conversation, reloads it, and keeps its id in the URL', async () => {
    const user = userEvent.setup();
    const state: ChatMockState = { conversations: [], details: {} };
    const fetchMock = makeChatFetchMock(state, {
      onStream: () => {
        state.conversations = [conversation(3, 'یک پرسش تازه', '2026-11-29T09:00:00.000Z')];
        state.details[3] = {
          conversation: state.conversations[0] as ChatConversationDto,
          messages: [
            {
              message: {
                id: 10,
                conversationId: 3,
                role: 1,
                content: 'یک پرسش تازه',
                sequence: 1,
                model: null,
                promptTokens: null,
                completionTokens: null,
                totalTokens: null,
                createdAt: '2026-11-29T09:00:00.000Z',
              },
              sources: [],
            },
            {
              message: {
                id: 11,
                conversationId: 3,
                role: 3,
                content: 'نخستین پاسخ',
                sequence: 2,
                model: null,
                promptTokens: null,
                completionTokens: null,
                totalTokens: null,
                createdAt: '2026-11-29T09:00:01.000Z',
              },
              sources: [],
            },
          ],
          page: 1,
          pageSize: 50,
          totalMessages: 2,
        };
      },
    });
    const { router } = await renderChat(fetchMock);

    await user.type(screen.getByRole('textbox', { name: fa.chat.composerLabel }), 'یک پرسش تازه');
    await user.keyboard('{Enter}');

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/chat/3');
    });
    expect(await screen.findByText('نخستین پاسخ')).toBeInTheDocument();
  });

  it('stops the generation when requested', async () => {
    const user = userEvent.setup();
    const stream = deferredStream();
    const fetchMock = makeChatFetchMock(
      { conversations: [], details: {} },
      { stream: () => stream.response },
    );
    await renderChat(fetchMock);

    const textarea = screen.getByRole('textbox', { name: fa.chat.composerLabel });
    await user.type(textarea, 'پرسشی که نیمه‌کاره می‌ماند');
    await user.keyboard('{Enter}');
    await user.click(await screen.findByRole('button', { name: fa.chat.stop }));

    await waitFor(() => {
      expect(screen.queryByRole('button', { name: fa.chat.stop })).toBeNull();
    });
  });

  it('inserts a new line on Shift+Enter instead of sending', async () => {
    const user = userEvent.setup();
    const fetchMock = makeChatFetchMock({ conversations: [], details: {} });
    await renderChat(fetchMock);

    const textarea = screen.getByRole('textbox', { name: fa.chat.composerLabel });
    await user.type(textarea, 'خط اول{Shift>}{Enter}{/Shift}خط دوم');

    expect(textarea).toHaveValue('خط اول\nخط دوم');
    expect(screen.queryByRole('button', { name: fa.chat.stop })).toBeNull();
    expect(screen.getByRole('button', { name: fa.chat.send })).toBeEnabled();
  });

  it('opens the mobile history sheet and closes it after selecting', async () => {
    const user = userEvent.setup();
    const fetchMock = makeChatFetchMock({
      conversations: CONVERSATIONS,
      details: { 1: CONVERSATION_1_DETAILS },
    });
    await renderChat(fetchMock);

    await user.click(screen.getByRole('button', { name: fa.chat.openHistory }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getAllByText(fa.chat.historyTitle).length).toBeGreaterThan(0);

    await user.click(within(dialog).getByRole('button', { name: /^فراخوانی API/ }));

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    });
    expect(screen.getByRole('heading', { level: 2, name: 'فراخوانی API' })).toBeInTheDocument();
  });

  it('shows a load error with a retry when the conversation request fails', async () => {
    const fetchMock = makeChatFetchMock(
      { conversations: CONVERSATIONS, details: {} },
      { detailsStatus: 500 },
    );
    await renderChat(fetchMock, '/chat/1');

    expect(await screen.findByText(fa.chat.loadErrorTitle)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: fa.chat.loadErrorRetry })).toBeInTheDocument();
  });

  it('renders in English, LTR, and the dark theme', async () => {
    localStorage.setItem('language', 'en');
    localStorage.setItem('theme', 'dark');

    const fetchMock = makeChatFetchMock({ conversations: [], details: {} });
    vi.stubGlobal('fetch', fetchMock);
    renderApp({ initialPath: '/chat' });
    await screen.findByRole('heading', { level: 1, name: en.nav.chat });

    expect(document.documentElement).toHaveAttribute('lang', 'en');
    expect(document.documentElement).toHaveAttribute('dir', 'ltr');
    expect(document.documentElement).toHaveClass('dark');
    expect(screen.getByRole('button', { name: en.chat.newChat })).toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: en.chat.composerLabel })).toBeInTheDocument();
  });
});
