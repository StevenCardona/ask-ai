import { es } from '@/i18n/es'
import { Badge } from '@/shared/components/Badge'
import type { UploadFileRow, UploadFileStatus } from '../../models/upload'

const statusTone = {
  waiting: 'neutral',
  processing: 'processing',
  uploaded: 'success',
  retrying: 'warning',
  failed: 'error',
} as const satisfies Record<UploadFileStatus, string>

/** One file of the batch: name, status badge and the last backend message. */
export function UploadProgressRow({ row }: { row: UploadFileRow }) {
  return (
    <li className="flex flex-col gap-1 py-3 sm:flex-row sm:items-center sm:gap-4">
      <span className="min-w-0 flex-1 truncate text-caption text-on-surface" title={row.fileName}>
        {row.fileName}
      </span>
      <span className="shrink-0">
        <Badge tone={statusTone[row.status]}>{es.documents.fileStatus[row.status]}</Badge>
      </span>
      {row.message ? <span className="text-label text-on-surface-muted sm:w-80 sm:shrink-0">{row.message}</span> : null}
    </li>
  )
}
