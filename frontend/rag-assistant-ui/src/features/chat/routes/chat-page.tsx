import { History, MessageSquare } from 'lucide-react';
import { useCallback, useState } from 'react';
import { useNavigate, useParams } from 'react-router';

import type { Conversation, MessageEnum } from '@/api/types/chat';
import { EmptyState } from '@/components/shared/empty-state';
import { ErrorState } from '@/components/shared/error-state';
import { Button } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { Dialog, DialogContent, DialogTitle } from '@/components/ui/dialog';
import { useLanguage } from '@/i18n/use-language';

import { ChatComposer } from '../components/chat-composer';
import { ChatEmptyState } from '../components/chat-empty-state';
import { ChatMessageList } from '../components/chat-message-list';
import { ConversationHistory } from '../components/conversation-history';
import {
  mapConversation,
  mapDetails,
  toWireHistory,
  useConversation,
  useConversations,
  useSendMessage,
} from '../hooks/use-chat';
import type { ChatConversation, ChatMessage } from '../types';

const DEFAULT_PAGE = 1;
const CONVERSATION_PAGE_SIZE = 20;
const DETAIL_PAGE_SIZE = 50;
const TITLE_MAX_LENGTH = 48;

/** Only a user turn is ever appended client-side; the rest comes from the server. */
const USER_ROLE: MessageEnum = 1;

function titleFromContent(content: string): string {
  const [firstLine = ''] = content.split('\n');
  const trimmed = firstLine.trim();
  return trimmed.length > TITLE_MAX_LENGTH
    ? `${trimmed.slice(0, TITLE_MAX_LENGTH - 1)}…`
    : trimmed;
}

export function ChatPage() {
  const { t } = useLanguage();
  const navigate = useNavigate();
  const { conversationId: conversationIdParam } = useParams();

  const [isHistoryOpen, setHistoryOpen] = useState(false);
  const [pendingMessages, setPendingMessages] = useState<ChatMessage[]>([]);

  const parsedConversationId = conversationIdParam
    ? Number.parseInt(conversationIdParam, 10)
    : null;
  const activeId =
    parsedConversationId !== null && Number.isFinite(parsedConversationId) && parsedConversationId > 0
      ? parsedConversationId
      : null;

  const conversationsQuery = useConversations(DEFAULT_PAGE, CONVERSATION_PAGE_SIZE);
  const detailsQuery = useConversation(activeId ?? 0, DEFAULT_PAGE, DETAIL_PAGE_SIZE);
  const sendMessage = useSendMessage();

  const allConversations: ChatConversation[] =
    conversationsQuery.data?.items?.map((item) => mapConversation(item)) ?? [];

  const activeConversation =
    activeId !== null && detailsQuery.data ? mapDetails(detailsQuery.data) : null;

  const isGenerating = sendMessage.isPending || sendMessage.isGenerating;
  const isLoading =
    conversationsQuery.isLoading || (activeId !== null && detailsQuery.isLoading);
  const loadError = activeId !== null ? detailsQuery.error : null;

  const messages: ChatMessage[] = [
    ...(activeConversation?.messages ?? []),
    ...pendingMessages,
  ];

  const selectConversation = useCallback(
    (id: string) => {
      setPendingMessages([]);
      setHistoryOpen(false);
      void navigate(`/chat/${id}`);
    },
    [navigate],
  );

  const startNewChat = useCallback(() => {
    setPendingMessages([]);
    setHistoryOpen(false);
    void navigate('/chat');
  }, [navigate]);

  const onSend = useCallback(
    (rawContent: string) => {
      const content = rawContent.trim();
      if (!content || isGenerating) {
        return;
      }

      const userMessage: ChatMessage = {
        id: `pending-user-${Date.now()}`,
        role: 'user',
        content,
        createdAt: new Date().toISOString(),
        sources: [],
      };
      setPendingMessages([userMessage]);

      const history: Conversation[] = [
        ...(activeConversation ? toWireHistory(activeConversation.messages) : []),
        { messageType: USER_ROLE, text: content, documentId: null },
      ];

      const onChunk = (text: string) => {
        setPendingMessages((current) => {
          const assistantId = 'pending-assistant';
          const existing = current.find((message) => message.id === assistantId);
          if (existing) {
            return current.map((message) =>
              message.id === assistantId
                ? { ...message, content: message.content + text }
                : message,
            );
          }
          return [
            ...current,
            {
              id: assistantId,
              role: 'assistant' as const,
              content: text,
              createdAt: new Date().toISOString(),
              sources: [],
            },
          ];
        });
      };

      sendMessage.mutate(
        {
          conversations: history,
          conversationId: activeId,
          title: activeId === null ? titleFromContent(content) : null,
          onChunk,
        },
        {
          onSuccess: () => {
            setPendingMessages([]);
            if (activeId === null) {
              void conversationsQuery.refetch().then((result) => {
                const newest = result.data?.items?.[0];
                if (newest) {
                  void navigate(`/chat/${newest.id}`, { replace: true });
                }
              });
            } else {
              void detailsQuery.refetch();
            }
          },
          onError: () => {
            setPendingMessages([]);
            if (activeId === null) {
              void conversationsQuery.refetch();
            } else {
              void detailsQuery.refetch();
            }
          },
        },
      );
    },
    [activeConversation, activeId, conversationsQuery, detailsQuery, isGenerating, navigate, sendMessage],
  );

  const stopGeneration = useCallback(() => {
    sendMessage.stopGeneration();
    setPendingMessages([]);
  }, [sendMessage]);

  return (
    <div className="flex h-[calc(100dvh-12rem)] min-h-[26rem] flex-col gap-3 lg:h-[calc(100dvh-11.5rem)] lg:gap-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <h1 className="text-xl font-semibold tracking-tight">{t.nav.chat}</h1>
        </div>
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="lg:hidden"
          onClick={() => setHistoryOpen(true)}
        >
          <History aria-hidden />
          {t.chat.openHistory}
        </Button>
      </div>

      <Card className="min-h-0 flex-1 flex-row overflow-hidden">
        <aside className="hidden w-72 shrink-0 border-e bg-sidebar/40 lg:block">
          <ConversationHistory
            conversations={allConversations}
            activeId={activeConversation?.id ?? null}
            onSelect={selectConversation}
            onNewChat={startNewChat}
          />
        </aside>

        <div className="flex min-h-0 min-w-0 flex-1 flex-col">
          <div className="flex items-center justify-between gap-3 border-b px-4 py-2.5">
            <h2 className="truncate text-sm font-medium">
              {activeConversation?.title || t.chat.untitled}
            </h2>
          </div>

          {isLoading ? (
            <div className="min-h-0 flex-1 overflow-y-auto p-4 sm:p-6">
              <EmptyState
                icon={MessageSquare}
                title={t.loading.generic}
                description={t.chat.loadingDescription}
              />
            </div>
          ) : loadError ? (
            <div className="min-h-0 flex-1 overflow-y-auto p-4 sm:p-6">
              <ErrorState
                title={t.chat.loadErrorTitle}
                description={t.chat.loadErrorDescription}
                action={
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => void detailsQuery.refetch()}
                  >
                    {t.chat.loadErrorRetry}
                  </Button>
                }
              />
            </div>
          ) : messages.length === 0 ? (
            <div className="min-h-0 flex-1 overflow-y-auto">
              <ChatEmptyState onSuggestion={onSend} />
            </div>
          ) : (
            <ChatMessageList messages={messages} isGenerating={isGenerating} />
          )}

          <ChatComposer
            isGenerating={isGenerating}
            onSend={onSend}
            onStop={stopGeneration}
          />
        </div>
      </Card>

      <Dialog open={isHistoryOpen} onOpenChange={setHistoryOpen}>
        <DialogContent side="start" className="flex flex-col" aria-describedby={undefined}>
          <DialogTitle className="sr-only">{t.chat.historyTitle}</DialogTitle>
          <ConversationHistory
            conversations={allConversations}
            activeId={activeConversation?.id ?? null}
            onSelect={selectConversation}
            onNewChat={startNewChat}
          />
        </DialogContent>
      </Dialog>
    </div>
  );
}
