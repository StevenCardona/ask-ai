import { Eye, Trash2 } from 'lucide-react'
import { es } from '@/i18n/es'
import { formatDate, formatFileSize } from '@/shared/utils/format'
import type { DocumentItem } from '../../models/document'

interface DocumentListItemProps {
  documentItem: DocumentItem
  /** Where the original PDF opens (new tab). */
  fileUrl: string
  onDelete: () => void
}

/** One document: PDF tile, name, size · pages · date, and the open / delete actions. */
export function DocumentListItem({ documentItem, fileUrl, onDelete }: DocumentListItemProps) {
  return (
    <li className="group flex items-start gap-3 rounded-lg px-2 py-3 transition-colors hover:bg-surface">
      <span className="mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-sm bg-error/15 text-[10px] font-bold text-error">
        {es.documents.pdfTile}
      </span>
      <div className="min-w-0 flex-1">
        <p className="text-caption font-medium wrap-anywhere text-on-surface">{documentItem.fileName}</p>
        <p className="mt-0.5 text-label text-on-surface-muted">
          {formatFileSize(documentItem.sizeBytes)} · {es.documents.pageCount(documentItem.pageCount)} ·{' '}
          {formatDate(documentItem.createdAt)}
        </p>
      </div>
      <div className="flex shrink-0 items-center gap-1">
        <a
          href={fileUrl}
          target="_blank"
          rel="noopener noreferrer"
          aria-label={es.documents.viewLabel(documentItem.fileName)}
          title={es.documents.view}
          className="inline-flex size-8 items-center justify-center rounded-md text-on-surface-muted transition-colors hover:bg-primary/15 hover:text-primary"
        >
          <Eye size={17} aria-hidden="true" />
        </a>
        <button
          type="button"
          onClick={onDelete}
          aria-label={es.documents.deleteLabel(documentItem.fileName)}
          title={es.documents.deleteConfirm}
          className="inline-flex size-8 cursor-pointer items-center justify-center rounded-md text-on-surface-muted transition-colors hover:bg-error/15 hover:text-error"
        >
          <Trash2 size={17} aria-hidden="true" />
        </button>
      </div>
    </li>
  )
}
