import { useMutation, useQueryClient } from '@tanstack/react-query'
import { chatApi } from '../apis/chatApi'
import { conversationListQueryKey, conversationMessagesQueryKey } from './chatQueryKeys'

export function useDeleteConversation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (conversationId: string) => {
      return chatApi.deleteConversation(conversationId)
    },
    onSuccess: (_result, conversationId) => {
      queryClient.removeQueries({ queryKey: conversationMessagesQueryKey(conversationId) })
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: conversationListQueryKey })
    },
  })
}
