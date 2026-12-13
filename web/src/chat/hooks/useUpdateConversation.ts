import { useMutation, useQueryClient } from '@tanstack/react-query'
import { chatApi } from '../apis/chatApi'
import type { UpdateConversationInput } from '../models/chat'
import { conversationListQueryKey } from './chatQueryKeys'

interface UpdateConversationVariables {
  conversationId: string
  input: UpdateConversationInput
}

export function useUpdateConversation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ conversationId, input }: UpdateConversationVariables) => {
      return chatApi.updateConversation(conversationId, input)
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: conversationListQueryKey })
    },
  })
}
