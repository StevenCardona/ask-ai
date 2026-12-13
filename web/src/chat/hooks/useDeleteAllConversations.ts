import { useMutation, useQueryClient } from '@tanstack/react-query'
import { chatApi } from '../apis/chatApi'
import { conversationListQueryKey, conversationsQueryKey } from './chatQueryKeys'

export function useDeleteAllConversations() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => {
      return chatApi.deleteAllConversations()
    },
    onSuccess: () => {
      queryClient.removeQueries({
        queryKey: conversationsQueryKey,
        predicate: (query) => {
          return query.queryKey[1] !== conversationListQueryKey[1]
        },
      })
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: conversationListQueryKey })
    },
  })
}
