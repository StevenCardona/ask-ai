import { useQuery } from '@tanstack/react-query'
import { chatApi } from '../apis/chatApi'
import { conversationListQueryKey } from './chatQueryKeys'

/** The caller's conversations, most recent activity first. */
export function useConversations() {
  return useQuery({
    queryKey: conversationListQueryKey,
    queryFn: () => {
      return chatApi.getConversations()
    },
  })
}
