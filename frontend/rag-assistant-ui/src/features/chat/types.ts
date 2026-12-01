/**
 * View models for the chat UI.
 *
 * They mirror the wire DTOs in `src/api/types/chat.ts`. Numeric backend ids
 * become strings for UI use, and nullable fields stay nullable: the source
 * contract carries only ids, page numbers, and scores, so the UI never invents
 * a document name or snippet.
 */

export type ChatRole = 'user' | 'assistant';

export interface ChatSource {
  id: string;
  documentId: number | null;
  page: number | null;
  score: number | null;
}

export interface ChatMessage {
  id: string;
  role: ChatRole;
  content: string;
  createdAt: string;
  sources: ChatSource[];
}

export interface ChatConversation {
  id: string;
  title: string | null;
  updatedAt: string;
  messages: ChatMessage[];
}
