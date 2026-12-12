import { X } from 'lucide-react'
import type { ReactNode } from 'react'
import { es } from '@/i18n/es'
import { ProgressBar } from '@/shared/components/ProgressBar'

interface UploadProgressProps {
  settledCount: number
  totalCount: number
  isUploading: boolean
  onClose: () => void
  /** One `UploadProgressRow` per file. */
  children: ReactNode
}

/** Panel with the batch progress; the rows are composed by the page. */
export function UploadProgress({ settledCount, totalCount, isUploading, onClose, children }: UploadProgressProps) {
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
            {es.documents.progressCount(settledCount, totalCount)}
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
      <ProgressBar value={totalCount === 0 ? 0 : settledCount / totalCount} label={es.documents.progressTitle} />
      <ul className="flex flex-col divide-y divide-outline-subtle">{children}</ul>
    </section>
  )
}
