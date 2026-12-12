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

export type UploadFileStatus = 'waiting' | 'processing' | 'uploaded' | 'retrying' | 'failed'

/** One file of the batch being uploaded, as shown in the live progress. */
export interface UploadFileRow {
  fileName: string
  status: UploadFileStatus
  /** Last backend message for this file, shown as it comes. */
  message?: string
}
