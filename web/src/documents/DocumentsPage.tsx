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
import { DocumentRow } from './components/DocumentsTable/DocumentRow'
import { DocumentsTable } from './components/DocumentsTable/DocumentsTable'
import { UploadProgress } from './components/UploadProgress/UploadProgress'
import { UploadProgressRow } from './components/UploadProgress/UploadProgressRow'
import { SelectedFiles } from './components/UploadZone/SelectedFiles'
import { UploadZone } from './components/UploadZone/UploadZone'
import { useDeleteDocument } from './hooks/useDeleteDocument'
import { useDocuments } from './hooks/useDocuments'
import { useDocumentUpload } from './hooks/useDocumentUpload'
import type { DocumentItem } from './models/document'

/** `/admin/documents` (smart): owns the data hooks and composes the dumb components. */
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
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-8 px-page-x py-8">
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

      <section className="flex flex-col gap-4">
        <h2 className="text-h3 text-on-background">{es.documents.listTitle}</h2>
        {documentsQuery.isPending ? (
          <div className="flex justify-center py-10">
            <Spinner size={28} />
          </div>
        ) : documentsQuery.isError ? (
          <Alert>{documentsQuery.error instanceof ApiError ? documentsQuery.error.detail : es.errors.generic}</Alert>
        ) : documentsQuery.data.length === 0 ? (
          <p className="rounded-lg border border-outline-subtle bg-surface/40 p-8 text-center text-caption text-on-surface-muted">
            {es.documents.empty}
          </p>
        ) : (
          <DocumentsTable>
            {documentsQuery.data.map((documentItem) => (
              <DocumentRow
                key={documentItem.id}
                documentItem={documentItem}
                onDelete={() => {
                  setDocumentToDelete(documentItem)
                }}
              />
            ))}
          </DocumentsTable>
        )}
      </section>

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
