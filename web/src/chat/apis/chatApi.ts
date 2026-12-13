import { httpClient, type ByteStream } from '@/shared/api/httpClient'
import type { AskQuestionInput, ChatMessage, Conversation, UpdateConversationInput } from '../models/chat'

/** Chat and conversation endpoints, any role, always the caller's own (api-reference §4.4, §4.5). */
export const chatApi = {
  /** Asks a question; the answer is the chat event stream (§6.2). Abort the signal to stop it. */
  askQuestion(askQuestionInput: AskQuestionInput, signal: AbortSignal): Promise<ByteStream> {
    return httpClient.stream('/chat', askQuestionInput, { signal })
  },

  getConversationMessages(conversationId: string): Promise<ChatMessage[]> {
    return httpClient.get<ChatMessage[]>(`/conversations/${conversationId}/messages`)
  },

  /** Most recent activity first. */
  getConversations(): Promise<Conversation[]> {
    return httpClient.get<Conversation[]>('/conversations')
  },

  /** Rename and set the full tag list. */
  updateConversation(conversationId: string, updateConversationInput: UpdateConversationInput): Promise<void> {
    return httpClient.patch<void>(`/conversations/${conversationId}`, updateConversationInput)
  },

  deleteConversation(conversationId: string): Promise<void> {
    return httpClient.delete<void>(`/conversations/${conversationId}`)
  },

  deleteAllConversations(): Promise<void> {
    return httpClient.delete<void>('/conversations')
  },
}
