import type { UploadEvent } from './documentsApi'

export type UploadFileStatus = 'waiting' | 'processing' | 'uploaded' | 'retrying' | 'failed'

export interface UploadFileRow {
  fileName: string
  status: UploadFileStatus
  /** Last backend message for this file, shown as it comes. */
  message?: string
}

export function createUploadRows(files: File[]): UploadFileRow[] {
  return files.map((file) => {
    return { fileName: file.name, status: 'waiting' }
  })
}

/** Applies one stream event to the per-file rows. A file the rows do not know yet is added at the end. */
export function applyUploadEvent(rows: UploadFileRow[], uploadEvent: UploadEvent): UploadFileRow[] {
  if (uploadEvent.name === 'done') {
    return rows
  }

  const nextStatus: UploadFileStatus =
    uploadEvent.name === 'started'
      ? 'processing'
      : uploadEvent.name === 'uploaded'
        ? 'uploaded'
        : uploadEvent.data.willRetry
          ? 'retrying'
          : 'failed'
  const updatedRow: UploadFileRow = {
    fileName: uploadEvent.data.fileName,
    status: nextStatus,
    message: uploadEvent.data.message,
  }

  if (!rows.some((row) => row.fileName === updatedRow.fileName)) {
    return [...rows, updatedRow]
  }
  return rows.map((row) => {
    return row.fileName === updatedRow.fileName ? updatedRow : row
  })
}

/** Files that will not change any more (saved, or failed without retry). */
export function countSettledRows(rows: UploadFileRow[]): number {
  return rows.filter((row) => row.status === 'uploaded' || row.status === 'failed').length
}
