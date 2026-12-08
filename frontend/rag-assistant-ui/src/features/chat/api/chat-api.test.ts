import { describe, expect, it } from 'vitest';

import { ApiError } from '@/api/api-error';

import { createChatSseParser, type ChatStreamEvent } from './chat-api';

function collect() {
  const events: ChatStreamEvent[] = [];
  const parser = createChatSseParser((event) => events.push(event));
  return { events, parser };
}

describe('createChatSseParser', () => {
  it('decodes JSON-encoded data frames into chunk events and ends the turn', () => {
    const { events, parser } = collect();
    parser.push('data: "hello "\n\ndata: "world"\n\n');
    parser.flush();

    expect(events).toEqual([
      { type: 'chunk', text: 'hello ' },
      { type: 'chunk', text: 'world' },
      { type: 'done' },
    ]);
  });

  it('treats [DONE] as the end of the turn', () => {
    const { events, parser } = collect();
    parser.push('data: "hi"\n\ndata: [DONE]\n\n');
    parser.flush();

    expect(events).toEqual([
      { type: 'chunk', text: 'hi' },
      { type: 'done' },
    ]);
  });

  it('keeps parsing when a frame is split across network chunks', () => {
    const { events, parser } = collect();
    parser.push('da');
    parser.push('ta: "spl');
    parser.push('it"\n\n');
    parser.flush();

    expect(events).toEqual([
      { type: 'chunk', text: 'split' },
      { type: 'done' },
    ]);
  });

  it('supports CRLF frame separators and comment lines', () => {
    const { events, parser } = collect();
    parser.push(': keep-alive\r\n\r\ndata: "crlf"\r\n\r\n');
    parser.flush();

    expect(events).toEqual([
      { type: 'chunk', text: 'crlf' },
      { type: 'done' },
    ]);
  });

  it('tolerates a plain, non-JSON data frame', () => {
    const { events, parser } = collect();
    parser.push('data: plain text\n\n');
    parser.flush();

    expect(events).toEqual([
      { type: 'chunk', text: 'plain text' },
      { type: 'done' },
    ]);
  });

  it('throws an ApiError when the server sends an error event', () => {
    const { parser } = collect();

    expect(() => parser.push('event: error\ndata: "upstream failed"\n\n')).toThrowError(ApiError);
  });

  it('emits a single done after flush and ignores later pushes', () => {
    const { events, parser } = collect();
    parser.flush();
    parser.push('data: "late"\n\n');

    expect(events).toEqual([{ type: 'done' }]);
  });
});
