import { ApiError } from '@/api/api-error';
import { request, requestStream } from '@/api/http-client';
import type {
  ChatConversationDtoPagedResultApiResponse,
  ChatDetailsDtoApiResponse,
  Conversation,
} from '@/api/types/chat';

const CHAT_BASE = '/api/Chat';

/**
 * List the authenticated user's conversations, newest activity first.
 * `GET /api/Chat?page&pageSize`
 */
export async function listConversations(
  page: number,
  pageSize: number,
): Promise<ChatConversationDtoPagedResultApiResponse['value']> {
  return request<ChatConversationDtoPagedResultApiResponse['value']>(
    `${CHAT_BASE}?page=${page}&pageSize=${pageSize}`,
    { method: 'GET' },
  );
}

/**
 * Get a conversation header, a page of messages in sequence order, and the
 * sources of every message. `GET /api/Chat/{id}?page&pageSize`
 */
export async function getConversation(
  id: number,
  page: number,
  pageSize: number,
): Promise<ChatDetailsDtoApiResponse['value']> {
  return request<ChatDetailsDtoApiResponse['value']>(
    `${CHAT_BASE}/${id}?page=${page}&pageSize=${pageSize}`,
    { method: 'GET' },
  );
}

/**
 * Events surfaced while a chat turn streams.
 * A failed stream rejects the promise instead of emitting an error event.
 */
export type ChatStreamEvent = { type: 'chunk'; text: string } | { type: 'done' };

export interface ChatSseParser {
  push: (text: string) => void;
  flush: () => void;
}

/**
 * Incremental Server-Sent Events parser for the chat stream.
 *
 * The backend writes `data: <json-encoded text>` frames, terminates the turn
 * with `data: "[DONE]"`, or reports a failure as
 * `event: error\ndata: "<message>"`. Exported so it can be unit tested without
 * a live stream.
 */
export function createChatSseParser(
  onEvent: (event: ChatStreamEvent) => void,
): ChatSseParser {
  let buffer = '';
  let finished = false;

  const handleFrame = (frame: string): boolean => {
    let eventType = 'message';
    const dataLines: string[] = [];

    for (const rawLine of frame.split('\n')) {
      const line = rawLine.endsWith('\r') ? rawLine.slice(0, -1) : rawLine;
      if (line.startsWith(':')) {
        continue;
      }
      if (line.startsWith('event:')) {
        eventType = line.slice(6).trim();
      } else if (line.startsWith('data:')) {
        dataLines.push(line.slice(5).replace(/^ /, ''));
      }
    }

    if (dataLines.length === 0) {
      return false;
    }

    const data = dataLines.join('\n');

    if (eventType === 'error') {
      throw new ApiError('server', decodeSseText(data) ?? 'Chat streaming failed');
    }

    if (data === '[DONE]') {
      onEvent({ type: 'done' });
      return true;
    }

    const chunk = decodeSseText(data);
    if (chunk !== null) {
      onEvent({ type: 'chunk', text: chunk });
    }
    return false;
  };

  return {
    push(text: string) {
      if (finished) {
        return;
      }
      buffer += text;

      let separator = findFrameSeparator(buffer);
      while (separator !== -1) {
        const frame = buffer.slice(0, separator.index);
        buffer = buffer.slice(separator.index + separator.length);
        if (handleFrame(frame)) {
          finished = true;
          buffer = '';
          return;
        }
        separator = findFrameSeparator(buffer);
      }
    },
    flush() {
      if (finished) {
        return;
      }
      finished = true;

      if (buffer.trim().length > 0) {
        const frame = buffer;
        buffer = '';
        if (handleFrame(frame)) {
          return;
        }
      }

      // A stream that ends without [DONE] still completed the answer.
      onEvent({ type: 'done' });
    },
  };
}

function findFrameSeparator(buffer: string): { index: number; length: number } | -1 {
  const lf = buffer.indexOf('\n\n');
  const crlf = buffer.indexOf('\r\n\r\n');

  if (lf === -1 && crlf === -1) {
    return -1;
  }
  if (crlf !== -1 && (lf === -1 || crlf < lf)) {
    return { index: crlf, length: 4 };
  }
  return { index: lf, length: 2 };
}

/** `[DONE]` and chunks arrive JSON-encoded; plain text frames are tolerated. */
function decodeSseText(data: string): string | null {
  try {
    const parsed: unknown = JSON.parse(data);
    return typeof parsed === 'string' ? parsed : null;
  } catch {
    return data;
  }
}

/**
 * Stream a chat turn via `POST /api/Chat/stream`.
 *
 * @param conversations - Full history ending with the new user message
 * @param conversationId - Existing conversation id, or null to create a new one
 * @param title - Optional title when a new conversation is created
 * @param onEvent - Called per streamed chunk and once when the turn ends
 * @param signal - AbortSignal wired to the composer's stop control
 */
export async function streamChat(
  conversations: readonly Conversation[],
  conversationId: number | null,
  title: string | null,
  onEvent: (event: ChatStreamEvent) => void,
  signal?: AbortSignal,
): Promise<void> {
  const params = new URLSearchParams();
  if (conversationId !== null) {
    params.set('conversationId', String(conversationId));
  }
  if (title !== null && title.trim() !== '') {
    params.set('title', title);
  }
  const query = params.toString();

  const options = {
    method: 'POST',
    body: conversations,
    ...(signal ? { signal } : {}),
  } satisfies Parameters<typeof requestStream>[1];

  await requestStream(
    `${CHAT_BASE}/stream${query ? `?${query}` : ''}`,
    options,
    async (response) => {
      if (!response.body) {
        throw new ApiError('contract', 'Streaming response has no body');
      }

      const parser = createChatSseParser(onEvent);
      const reader = response.body.getReader();
      const decoder = new TextDecoder();

      // A stop request must interrupt the read even when the response body does
      // not surface the abort on its own, so race every read against the signal.
      let rejectAbort: (() => void) | null = null;
      const abortPromise = signal
        ? new Promise<never>((_, reject) => {
            rejectAbort = () => reject(new ApiError('aborted', 'Request was aborted'));
          })
        : null;
      const handleAbort = () => rejectAbort?.();

      if (signal && abortPromise) {
        // Keep a rejected promise from becoming an unhandled rejection when the
        // stream completes before the caller stops it.
        void abortPromise.catch(() => {});
        if (signal.aborted) {
          handleAbort();
        } else {
          signal.addEventListener('abort', handleAbort, { once: true });
        }
      }

      try {
        for (;;) {
          const result = abortPromise
            ? await Promise.race([reader.read(), abortPromise])
            : await reader.read();
          if (result.done) {
            break;
          }
          parser.push(decoder.decode(result.value, { stream: true }));
        }
        parser.push(decoder.decode());
        parser.flush();
      } finally {
        signal?.removeEventListener('abort', handleAbort);
        reader.releaseLock();
      }
    },
  );
}
