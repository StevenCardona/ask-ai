import { useQuery } from '@tanstack/react-query'
import { documentsApi } from '../apis/documentsApi'
import { documentsQueryKey } from './documentsQueryKeys'

export function useDocuments() {
  return useQuery({
    queryKey: documentsQueryKey,
    queryFn: () => {
      return documentsApi.getDocuments()
    },
  })
}
