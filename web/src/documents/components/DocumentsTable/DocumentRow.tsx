import { Trash2 } from 'lucide-react'
import { es } from '@/i18n/es'
import { Badge } from '@/shared/components/Badge'
import { formatDate, formatFileSize } from '@/shared/utils/format'
import type { DocumentItem } from '../../models/document'

interface DocumentRowProps {
  documentItem: DocumentItem
  onDelete: () => void
}

export function DocumentRow({ documentItem, onDelete }: DocumentRowProps) {
  return (
    <tr className="border-t border-outline-subtle hover:bg-surface/40">
      <td className="px-4 py-3">
        <div className="flex items-center gap-3">
          <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-sm bg-error/15 text-[10px] font-bold text-error">
            {es.documents.pdfTile}
          </span>
          <span className="break-all text-on-surface">{documentItem.fileName}</span>
        </div>
      </td>
      <td className="px-4 py-3 whitespace-nowrap text-on-surface-muted">{formatFileSize(documentItem.sizeBytes)}</td>
      <td className="px-4 py-3 whitespace-nowrap text-on-surface-muted">
        {es.documents.pageCount(documentItem.pageCount)}
      </td>
      <td className="px-4 py-3">
        {documentItem.usedOcr ? (
          <span title={es.documents.ocrHint}>
            <Badge tone="neutral">{es.documents.ocrBadge}</Badge>
          </span>
        ) : null}
      </td>
      <td className="px-4 py-3 whitespace-nowrap text-on-surface-muted">{formatDate(documentItem.createdAt)}</td>
      <td className="px-4 py-3 text-right">
        <button
          type="button"
          onClick={onDelete}
          aria-label={es.documents.deleteLabel(documentItem.fileName)}
          title={es.documents.deleteConfirm}
          className="inline-flex size-9 cursor-pointer items-center justify-center rounded-md text-on-surface-muted transition-colors hover:bg-error/15 hover:text-error"
        >
          <Trash2 size={18} aria-hidden="true" />
        </button>
      </td>
    </tr>
  )
}
