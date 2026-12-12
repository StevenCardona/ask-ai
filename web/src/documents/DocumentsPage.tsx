import { Plus } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiClient'
import { Button } from '@/shared/ui/Button'
import { useToast } from '@/shared/ui/useToast'
import { DocumentsTable } from './DocumentsTable'
import { useUploadDocuments, type UploadEvent } from './documentsApi'
import { UploadProgress } from './UploadProgress'
import { applyUploadEvent, createUploadRows, type UploadFileRow } from './uploadRows'
import { UploadZone } from './UploadZone'

function isPdf(file: File): boolean {
  return file.name.toLowerCase().endsWith('.pdf') || file.type === 'application/pdf'
}

export function DocumentsPage() {
  const showToast = useToast()
  const fileInputRef = useRef<HTMLInputElement>(null)
  const [selectedFiles, setSelectedFiles] = useState<File[]>([])
  const [ignoredMessage, setIgnoredMessage] = useState<string | null>(null)
  const [uploadRows, setUploadRows] = useState<UploadFileRow[]>([])

  const uploadMutation = useUploadDocuments((uploadEvent: UploadEvent) => {
    if (uploadEvent.name === 'done') {
      showToast({ tone: uploadEvent.data.failed.length === 0 ? 'success' : 'error', message: uploadEvent.data.message })
      return
    }
    setUploadRows((currentRows) => applyUploadEvent(currentRows, uploadEvent))
  })
  const isUploading = uploadMutation.isPending

  // Closing or reloading the tab during an upload asks first; the API keeps processing either way.
  useEffect(() => {
    if (!isUploading) {
      return
    }
    const warnBeforeUnload = (beforeUnloadEvent: BeforeUnloadEvent) => {
      beforeUnloadEvent.preventDefault()
    }
    window.addEventListener('beforeunload', warnBeforeUnload)
    return () => {
      window.removeEventListener('beforeunload', warnBeforeUnload)
    }
  }, [isUploading])

  function addFiles(files: File[]) {
    const pdfFiles = files.filter(isPdf)
    const ignoredFiles = files.filter((file) => !isPdf(file))
    setIgnoredMessage(
      ignoredFiles.length > 0 ? es.documents.ignoredFiles(ignoredFiles.map((file) => file.name).join(', ')) : null,
    )
    setSelectedFiles((currentFiles) => {
      const newFiles = pdfFiles.filter(
        (pdfFile) => !currentFiles.some((currentFile) => currentFile.name === pdfFile.name),
      )
      return [...currentFiles, ...newFiles]
    })
  }

  function startUpload() {
    const filesToUpload = selectedFiles
    setUploadRows(createUploadRows(filesToUpload))
    setSelectedFiles([])
    setIgnoredMessage(null)
    uploadMutation.mutate(filesToUpload, {
      onError: (uploadError) => {
        // ApiError = refused before the stream started (400, 413, 429…): nothing was processed, keep the selection.
        // Anything else broke the stream halfway: keep the rows that already arrived.
        if (uploadError instanceof ApiError) {
          setUploadRows([])
          setSelectedFiles(filesToUpload)
        }
        showToast({ tone: 'error', message: uploadError instanceof ApiError ? uploadError.detail : es.errors.network })
      },
    })
  }

  return (
    <div className="mx-auto flex w-full max-w-6xl flex-col gap-8 px-page-x py-8">
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="text-h2 text-on-background">{es.documents.title}</h1>
          <p className="mt-1 text-caption text-on-surface-muted">{es.documents.subtitle}</p>
        </div>
        <Button
          icon={Plus}
          disabled={isUploading}
          onClick={() => {
            fileInputRef.current?.click()
          }}
        >
          {es.documents.pickFiles}
        </Button>
      </header>

      <UploadZone
        selectedFiles={selectedFiles}
        fileInputRef={fileInputRef}
        disabled={isUploading}
        onAddFiles={addFiles}
        onRemoveFile={(fileName) => {
          setSelectedFiles((currentFiles) => currentFiles.filter((file) => file.name !== fileName))
        }}
        onUpload={startUpload}
      />
      {ignoredMessage ? (
        <p role="alert" className="-mt-4 text-caption text-warning">
          {ignoredMessage}
        </p>
      ) : null}

      {uploadRows.length > 0 ? (
        <UploadProgress
          rows={uploadRows}
          isUploading={isUploading}
          onClose={() => {
            setUploadRows([])
          }}
        />
      ) : null}

      <DocumentsTable />
    </div>
  )
}
