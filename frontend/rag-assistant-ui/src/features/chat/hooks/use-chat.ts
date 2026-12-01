import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useRef, useState } from 'react';

import type {
  ChatConversationDto,
  ChatDetailsDto,
  Conversation,
  MessageEnum,
} from '@/api/types/chat';

import { getConversation, listConversations, streamChat } from '../api/chat-api';
import type { ChatConversation, ChatMessage, ChatRole, ChatSource } from '../types';

/** The backend also emits System/Manager/Unknown messages; the UI shows user and assistant turns. */
const USER_ROLE: MessageEnum = 1;
const ASSISTANT_ROLE: MessageEnum = 3;

function roleFromEnum(value: MessageEnum): ChatRole | null {
  switch (value) {
    case USER_ROLE:
      return 'user';
    case ASSISTANT_ROLE:
      return 'assistant';
    default:
      return null;
  }
}

export function mapSource(source: {
  id: number;
  documentId: number | null;
  pageNumber: number | null;
  score: number | null;
}): ChatSource {
  return {
    id: String(source.id),
    documentId: source.documentId,
    page: source.pageNumber,
    score: source.score,
  };
}

function mapMessage(details: {
  message: {
    id: number;
    role: MessageEnum;
    content: string;
    sequence: number;
    createdAt: string;
  };
  sources: readonly {
    id: number;
    documentId: number | null;
    pageNumber: number | null;
    score: number | null;
  }[];
}): ChatMessage | null {
  const role = roleFromEnum(details.message.role);
  if (role === null) {
    return null;
  }

  return {
    id: String(details.message.id),
    role,
    content: details.message.content,
    createdAt: details.message.createdAt,
    sources: details.sources.map(mapSource),
  };
}

/** Header-only view of a conversation, used by the history list. */
export function mapConversation(dto: ChatConversationDto): ChatConversation {
  return {
    id: String(dto.id),
    title: dto.title,
    updatedAt: dto.updatedAt,
    messages: [],
  };
}

/** Full conversation with its message page, ordered by the backend sequence. */
export function mapDetails(dto: ChatDetailsDto): ChatConversation {
  const messages = [...dto.messages]
    .sort((left, right) => left.message.sequence - right.message.sequence)
    .map(mapMessage)
    .filter((message): message is ChatMessage => message !== null);

  return {
    id: String(dto.conversation.id),
    title: dto.conversation.title,
    updatedAt: dto.conversation.updatedAt,
    messages,
  };
}

/** Convert the UI history into the wire `Conversation[]` the stream endpoint expects. */
export function toWireHistory(messages: readonly ChatMessage[]): Conversation[] {
  return messages.map((message) => ({
    messageType: message.role === 'user' ? USER_ROLE : ASSISTANT_ROLE,
    text: message.content,
    documentId: null,
  }));
}

/** Query hook: the authenticated user's conversations, newest activity first. */
export function useConversations(page: number, pageSize: number) {
  return useQuery({
    queryKey: ['conversations', page, pageSize],
    queryFn: () => listConversations(page, pageSize),
    staleTime: 30_000,
  });
}

/** Query hook: one conversation's header and message page. */
export function useConversation(id: number, page: number, pageSize: number) {
  return useQuery({
    queryKey: ['conversation', id, page, pageSize],
    queryFn: () => getConversation(id, page, pageSize),
    enabled: id > 0,
    staleTime: 30_000,
  });
}

interface SendMessageVariables {
  conversations: readonly Conversation[];
  conversationId: number | null;
  title: string | null;
  onChunk: (text: string) => void;
}

/**
 * Mutation hook for one streaming turn.
 *
 * The backend persists the turn only when the request body ends with a user
 * message, so the caller refetches the conversation (or the list, for a new
 * conversation) after the stream completes.
 */
export function useSendMessage() {
  const queryClient = useQueryClient();
  const [isGenerating, setIsGenerating] = useState(false);
  const streamController = useRef<AbortController | null>(null);

  const mutation = useMutation({
    mutationFn: async ({
      conversations,
      conversationId,
      title,
      onChunk,
    }: SendMessageVariables) => {
      setIsGenerating(true);
      const controller = new AbortController();
      streamController.current = controller;

      try {
        await streamChat(
          conversations,
          conversationId,
          title,
          (event) => {
            if (event.type === 'chunk') {
              onChunk(event.text);
            }
          },
          controller.signal,
        );
      } finally {
        streamController.current = null;
        setIsGenerating(false);
      }
    },
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['conversations'] });
    },
  });

  const stopGeneration = useCallback(() => {
    streamController.current?.abort();
    streamController.current = null;
    setIsGenerating(false);
  }, []);

  return { ...mutation, isGenerating, stopGeneration };
}
