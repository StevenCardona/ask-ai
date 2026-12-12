import { Plus } from 'lucide-react'
import { useRef, useState } from 'react'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { Alert } from '@/shared/components/Alert'
import { Button } from '@/shared/components/Button'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { PageHeader } from '@/shared/components/PageHeader'
import { Spinner } from '@/shared/components/Spinner'
import { useToast } from '@/shared/hooks/useToast'
import { documentsApi } from './apis/documentsApi'
import { DocumentList } from './components/DocumentList/DocumentList'
import { DocumentListItem } from './components/DocumentList/DocumentListItem'
import { UploadProgress } from './components/UploadProgress/UploadProgress'
import { UploadProgressRow } from './components/UploadProgress/UploadProgressRow'
import { SelectedFiles } from './components/UploadZone/SelectedFiles'
import { UploadZone } from './components/UploadZone/UploadZone'
import { useDeleteDocument } from './hooks/useDeleteDocument'
import { useDocuments } from './hooks/useDocuments'
import { useDocumentUpload } from './hooks/useDocumentUpload'
import type { DocumentItem } from './models/document'

/**
 * `/admin/documents` (smart): owns the data hooks and composes the dumb components.
 * Desktop: documents panel on the left, upload on the right. Phone: upload first, then the list.
 */
export function DocumentsPage() {
  const showToast = useToast()
  const fileInputRef = useRef<HTMLInputElement>(null)
  const upload = useDocumentUpload()
  const documentsQuery = useDocuments()
  const deleteMutation = useDeleteDocument()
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
    <div className="flex flex-1 flex-col lg:h-[calc(100dvh-var(--spacing-header-h))] lg:flex-row">
      <aside className="order-2 border-t border-outline-subtle bg-surface/30 lg:order-1 lg:flex lg:w-96 lg:shrink-0 lg:flex-col lg:border-t-0 lg:border-r">
        <DocumentList documentCount={documentsQuery.data?.length}>
          {documentsQuery.isPending ? (
            <div className="flex justify-center py-10">
              <Spinner size={28} />
            </div>
          ) : documentsQuery.isError ? (
            <div className="px-2">
              <Alert>
                {documentsQuery.error instanceof ApiError ? documentsQuery.error.detail : es.errors.generic}
              </Alert>
            </div>
          ) : documentsQuery.data.length === 0 ? (
            <p className="px-2 py-8 text-center text-caption text-on-surface-muted">{es.documents.empty}</p>
          ) : (
            <ul className="flex flex-col gap-1">
              {documentsQuery.data.map((documentItem) => (
                <DocumentListItem
                  key={documentItem.id}
                  documentItem={documentItem}
                  fileUrl={documentsApi.getDocumentFileUrl(documentItem.id)}
                  onDelete={() => {
                    setDocumentToDelete(documentItem)
                  }}
                />
              ))}
            </ul>
          )}
        </DocumentList>
      </aside>

      <div className="order-1 min-w-0 flex-1 lg:order-2 lg:overflow-y-auto">
        <div className="mx-auto flex w-full max-w-4xl flex-col gap-8 px-page-x py-8">
          <PageHeader
            title={es.documents.title}
            subtitle={es.documents.subtitle}
            actions={
              <Button
                icon={Plus}
                disabled={upload.isUploading}
                onClick={() => {
                  fileInputRef.current?.click()
                }}
              >
                {es.documents.pickFiles}
              </Button>
            }
          />

          <section className="flex flex-col gap-4">
            <UploadZone fileInputRef={fileInputRef} disabled={upload.isUploading} onFilesSelected={upload.addFiles} />
            {upload.selectedFiles.length > 0 ? (
              <SelectedFiles
                files={upload.selectedFiles}
                disabled={upload.isUploading}
                onRemove={upload.removeFile}
                onUpload={upload.startUpload}
              />
            ) : null}
            {upload.ignoredFileNames.length > 0 ? (
              <Alert tone="warning">{es.documents.ignoredFiles(upload.ignoredFileNames.join(', '))}</Alert>
            ) : null}
          </section>

          {upload.uploadRows.length > 0 ? (
            <UploadProgress
              settledCount={upload.settledCount}
              totalCount={upload.uploadRows.length}
              isUploading={upload.isUploading}
              onClose={upload.closeProgress}
            >
              {upload.uploadRows.map((row) => (
                <UploadProgressRow key={row.fileName} row={row} />
              ))}
            </UploadProgress>
          ) : null}
        </div>
      </div>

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
    </div>
  )
}
