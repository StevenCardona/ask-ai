import { useMutation, useQueryClient } from '@tanstack/react-query'
import { documentsApi } from '../apis/documentsApi'
import { documentsQueryKey } from './documentsQueryKeys'

export function useDeleteDocument() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (documentId: string) => {
      return documentsApi.deleteDocument(documentId)
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: documentsQueryKey })
    },
  })
}
