import { httpClient, type ByteStream } from '@/shared/api/httpClient'
import type { AskQuestionInput, ChatMessage } from '../models/chat'

/** Chat endpoints, any role (api-reference §4.4, §4.5). */
export const chatApi = {
  /** Asks a question; the answer is the chat event stream (§6.2). Abort the signal to stop it. */
  askQuestion(askQuestionInput: AskQuestionInput, signal: AbortSignal): Promise<ByteStream> {
    return httpClient.stream('/chat', askQuestionInput, { signal })
  },

  getConversationMessages(conversationId: string): Promise<ChatMessage[]> {
    return httpClient.get<ChatMessage[]>(`/conversations/${conversationId}/messages`)
  },
}
