import { X } from 'lucide-react'
import { es } from '@/i18n/es'
import { Badge } from '@/shared/ui/Badge'
import { ProgressBar } from '@/shared/ui/ProgressBar'
import { countSettledRows, type UploadFileRow, type UploadFileStatus } from './uploadRows'

const statusTone = {
  waiting: 'neutral',
  processing: 'processing',
  uploaded: 'success',
  retrying: 'warning',
  failed: 'error',
} as const satisfies Record<UploadFileStatus, string>

interface UploadProgressProps {
  rows: UploadFileRow[]
  isUploading: boolean
  /** Hides the finished panel. */
  onClose: () => void
}

/** Live state of every file of the batch, with the backend messages as they arrive. */
export function UploadProgress({ rows, isUploading, onClose }: UploadProgressProps) {
  const settledCount = countSettledRows(rows)

  return (
    <section
      className="flex flex-col gap-4 rounded-xl border border-outline-subtle bg-surface/40 p-5"
      aria-live="polite"
    >
      <div className="flex items-center justify-between gap-3">
        <h2 className="text-h3 text-on-background">
          {isUploading ? es.documents.progressTitle : es.documents.progressDone}
        </h2>
        <div className="flex items-center gap-2">
          <span className="text-caption text-on-surface-muted">
            {es.documents.progressCount(settledCount, rows.length)}
          </span>
          {isUploading ? null : (
            <button
              type="button"
              onClick={onClose}
              aria-label={es.common.close}
              className="cursor-pointer rounded-md p-1.5 text-on-surface-muted hover:bg-surface hover:text-on-surface"
            >
              <X size={16} aria-hidden="true" />
            </button>
          )}
        </div>
      </div>
      <ProgressBar value={rows.length === 0 ? 0 : settledCount / rows.length} label={es.documents.progressTitle} />
      <ul className="flex flex-col divide-y divide-outline-subtle">
        {rows.map((row) => (
          <li key={row.fileName} className="flex flex-col gap-1 py-3 sm:flex-row sm:items-center sm:gap-4">
            <span className="min-w-0 flex-1 truncate text-caption text-on-surface" title={row.fileName}>
              {row.fileName}
            </span>
            <span className="shrink-0">
              <Badge tone={statusTone[row.status]}>{es.documents.fileStatus[row.status]}</Badge>
            </span>
            {row.message ? (
              <span className="text-label text-on-surface-muted sm:w-80 sm:shrink-0">{row.message}</span>
            ) : null}
          </li>
        ))}
      </ul>
    </section>
  )
}
