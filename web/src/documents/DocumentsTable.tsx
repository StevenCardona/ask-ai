import { Trash2 } from 'lucide-react'
import { useState } from 'react'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiClient'
import { formatDate, formatFileSize } from '@/shared/format'
import { Badge } from '@/shared/ui/Badge'
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog'
import { Spinner } from '@/shared/ui/Spinner'
import { useToast } from '@/shared/ui/useToast'
import { useDeleteDocument, useDocuments, type DocumentItem } from './documentsApi'

/** "Tus documentos": every uploaded PDF with size, pages, OCR flag, date and delete. */
export function DocumentsTable() {
  const documentsQuery = useDocuments()
  const deleteMutation = useDeleteDocument()
  const showToast = useToast()
  const [documentToDelete, setDocumentToDelete] = useState<DocumentItem | null>(null)

  function confirmDelete() {
    if (documentToDelete === null) {
      return
    }
    deleteMutation.mutate(documentToDelete.id, {
      onSuccess: () => {
        showToast({ tone: 'success', message: es.documents.deleted })
      },
      onError: (deleteError) => {
        showToast({ tone: 'error', message: deleteError instanceof ApiError ? deleteError.detail : es.errors.generic })
      },
      onSettled: () => {
        setDocumentToDelete(null)
      },
    })
  }

  return (
    <section className="flex flex-col gap-4">
      <h2 className="text-h3 text-on-background">{es.documents.listTitle}</h2>

      {documentsQuery.isPending ? (
        <div className="flex justify-center py-10">
          <Spinner size={28} />
        </div>
      ) : documentsQuery.isError ? (
        <p role="alert" className="rounded-lg border border-error/40 bg-error-container/40 p-4 text-caption">
          {documentsQuery.error instanceof ApiError ? documentsQuery.error.detail : es.errors.generic}
        </p>
      ) : documentsQuery.data.length === 0 ? (
        <p className="rounded-lg border border-outline-subtle bg-surface/40 p-8 text-center text-caption text-on-surface-muted">
          {es.documents.empty}
        </p>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-outline-subtle">
          <table className="w-full min-w-[640px] text-left text-caption">
            <thead className="bg-surface/60 text-label text-on-surface-muted">
              <tr>
                <th className="px-4 py-3 font-medium">{es.documents.columns.name}</th>
                <th className="px-4 py-3 font-medium">{es.documents.columns.size}</th>
                <th className="px-4 py-3 font-medium">{es.documents.columns.pages}</th>
                <th className="px-4 py-3 font-medium">{es.documents.columns.ocr}</th>
                <th className="px-4 py-3 font-medium">{es.documents.columns.date}</th>
                <th className="px-4 py-3 font-medium">
                  <span className="sr-only">{es.documents.columns.actions}</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {documentsQuery.data.map((documentItem) => (
                <tr key={documentItem.id} className="border-t border-outline-subtle hover:bg-surface/40">
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-3">
                      <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-sm bg-error/15 text-[10px] font-bold text-error">
                        {es.documents.pdfTile}
                      </span>
                      <span className="break-all text-on-surface">{documentItem.fileName}</span>
                    </div>
                  </td>
                  <td className="px-4 py-3 whitespace-nowrap text-on-surface-muted">
                    {formatFileSize(documentItem.sizeBytes)}
                  </td>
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
                  <td className="px-4 py-3 whitespace-nowrap text-on-surface-muted">
                    {formatDate(documentItem.createdAt)}
                  </td>
                  <td className="px-4 py-3 text-right">
                    <button
                      type="button"
                      onClick={() => {
                        setDocumentToDelete(documentItem)
                      }}
                      aria-label={es.documents.deleteLabel(documentItem.fileName)}
                      title={es.documents.deleteConfirm}
                      className="inline-flex size-9 cursor-pointer items-center justify-center rounded-md text-on-surface-muted transition-colors hover:bg-error/15 hover:text-error"
                    >
                      <Trash2 size={18} aria-hidden="true" />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <ConfirmDialog
        open={documentToDelete !== null}
        title={es.documents.deleteTitle}
        message={documentToDelete ? es.documents.deleteMessage(documentToDelete.fileName) : ''}
        confirmLabel={es.documents.deleteConfirm}
        loading={deleteMutation.isPending}
        onConfirm={confirmDelete}
        onCancel={() => {
          setDocumentToDelete(null)
        }}
      />
    </section>
  )
}
