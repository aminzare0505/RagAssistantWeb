import { MessageSquarePlus } from 'lucide-react';
import { useId } from 'react';

import { Button } from '@/components/ui/button';
import { useLanguage } from '@/i18n/use-language';
import { cn } from '@/lib/utils';

import { formatShortDate } from '../lib/format';
import type { ChatConversation } from '../types';

interface ConversationHistoryProps {
  conversations: ChatConversation[];
  activeId: string | null;
  onSelect: (id: string) => void;
  onNewChat: () => void;
}

export function ConversationHistory({
  conversations,
  activeId,
  onSelect,
  onNewChat,
}: ConversationHistoryProps) {
  const { t, language } = useLanguage();
  const headingId = useId();

  return (
    <div className="flex h-full min-h-0 flex-col p-3">
      <div className="flex items-center pe-10 lg:pe-0">
        <h2 id={headingId} className="text-sm font-semibold">
          {t.chat.historyTitle}
        </h2>
      </div>

      <Button type="button" size="sm" className="mt-3 w-full justify-start" onClick={onNewChat}>
        <MessageSquarePlus aria-hidden />
        {t.chat.newChat}
      </Button>

      {conversations.length === 0 ? (
        <div className="mt-3 rounded-lg border border-dashed p-3 text-center">
          <p className="text-sm font-medium">{t.chat.noConversationsTitle}</p>
          <p className="mt-1 text-xs leading-6 text-muted-foreground">
            {t.chat.noConversationsDescription}
          </p>
        </div>
      ) : (
        <ul
          className="mt-3 min-h-0 flex-1 space-y-1 overflow-y-auto pe-1"
          aria-labelledby={headingId}
        >
          {conversations.map((conversation) => {
            const isActive = conversation.id === activeId;
            return (
              <li key={conversation.id}>
                <div
                  className={cn(
                    'flex items-center gap-1 rounded-md border border-transparent',
                    isActive && 'border-border bg-secondary',
                  )}
                >
                  <button
                    type="button"
                    onClick={() => onSelect(conversation.id)}
                    aria-current={isActive ? 'true' : undefined}
                    className="min-w-0 flex-1 rounded-md px-2.5 py-2 text-start"
                  >
                    <span className="block truncate text-sm font-medium">
                      {conversation.title || t.chat.untitled}
                    </span>
                    <span className="mt-0.5 flex items-center gap-2 text-[11px] text-muted-foreground">
                      <time dateTime={conversation.updatedAt}>
                        {formatShortDate(conversation.updatedAt, language)}
                      </time>
                    </span>
                  </button>
                </div>
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}
