import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { request, requestStream } from '@/shared/api/apiClient'
import { readServerSentEvents } from '@/shared/api/readServerSentEvents'

export interface DocumentItem {
  id: string
  fileName: string
  pageCount: number
  sizeBytes: number
  usedOcr: boolean
  createdAt: string
}

/** Upload stream events (api-reference §6.1). */
export type UploadEvent =
  | { name: 'started'; data: { fileName: string; message: string; position: number; total: number } }
  | {
      name: 'uploaded'
      data: { fileName: string; message: string; documentId: string; pageCount: number; usedOcr: boolean }
    }
  | { name: 'failed'; data: { fileName: string; message: string; code: string; willRetry: boolean } }
  | {
      name: 'done'
      data: { uploaded: number; failed: { fileName: string; code: string; message: string }[]; message: string }
    }

const documentsQueryKey = ['documents'] as const

export function useDocuments() {
  return useQuery({
    queryKey: documentsQueryKey,
    queryFn: () => {
      return request<DocumentItem[]>('/api/documents')
    },
  })
}

export function useDeleteDocument() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (documentId: string) => {
      return request<void>(`/api/documents/${documentId}`, { method: 'DELETE' })
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: documentsQueryKey })
    },
  })
}

/** Uploads the files in one request and reports every stream event; the list is refreshed when it ends. */
export function useUploadDocuments(onEvent: (uploadEvent: UploadEvent) => void) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (files: File[]) => {
      const formData = new FormData()
      for (const file of files) {
        formData.append('files', file, file.name)
      }
      const response = await requestStream('/api/documents', { method: 'POST', body: formData })
      await readServerSentEvents(response, (serverSentEvent) => {
        onEvent(serverSentEvent as UploadEvent)
      })
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: documentsQueryKey })
    },
  })
}
