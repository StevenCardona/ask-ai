import { useQuery } from '@tanstack/react-query'
import { chatApi } from '../apis/chatApi'
import { conversationMessagesQueryKey } from './chatQueryKeys'

/** Saved messages of a conversation; nothing to load for a new chat. */
export function useConversationMessages(conversationId: string | undefined) {
  return useQuery({
    queryKey: conversationMessagesQueryKey(conversationId ?? 'new'),
    queryFn: () => {
      return chatApi.getConversationMessages(conversationId as string)
    },
    enabled: conversationId !== undefined,
  })
}
