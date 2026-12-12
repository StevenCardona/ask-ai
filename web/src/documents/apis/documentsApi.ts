import { httpClient, type ByteStream } from '@/shared/api/httpClient'
import type { DocumentItem } from '../models/document'

/** Documents endpoints, Admin only (api-reference §4.3). */
export const documentsApi = {
  getDocuments(): Promise<DocumentItem[]> {
    return httpClient.get<DocumentItem[]>('/documents')
  },

  deleteDocument(documentId: string): Promise<void> {
    return httpClient.delete<void>(`/documents/${documentId}`)
  },

  /**
   * URL of the original PDF, opened by the browser in a new tab (its viewer shows, downloads and prints it).
   * A navigation, not an `httpClient` call: the session cookie goes with it because the app and the API share origin.
   */
  getDocumentFileUrl(documentId: string): string {
    return `/api/documents/${documentId}/file`
  },

  /** Sends the PDFs as `files` parts; the answer is the upload event stream (§6.1). */
  uploadDocuments(files: File[]): Promise<ByteStream> {
    const formData = new FormData()
    for (const file of files) {
      formData.append('files', file, file.name)
    }
    return httpClient.stream('/documents', formData)
  },
}
