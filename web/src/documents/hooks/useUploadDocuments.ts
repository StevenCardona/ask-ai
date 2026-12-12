import { useMutation, useQueryClient } from '@tanstack/react-query'
import { readServerSentEvents } from '@/shared/api/readServerSentEvents'
import { documentsApi } from '../apis/documentsApi'
import type { UploadEvent } from '../models/upload'
import { documentsQueryKey } from './documentsQueryKeys'

/** Uploads the files in one request and reports every stream event; the list is refreshed when it ends. */
export function useUploadDocuments(onEvent: (uploadEvent: UploadEvent) => void) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (files: File[]) => {
      const eventStream = await documentsApi.uploadDocuments(files)
      await readServerSentEvents(eventStream, (serverSentEvent) => {
        onEvent(serverSentEvent as UploadEvent)
      })
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: documentsQueryKey })
    },
  })
}
