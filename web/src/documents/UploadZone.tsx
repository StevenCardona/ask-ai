import { CloudUpload, Upload, X } from 'lucide-react'
import { useState, type DragEvent, type RefObject } from 'react'
import { es } from '@/i18n/es'
import { formatFileSize } from '@/shared/format'
import { maxUploadBatchBytes } from '@/shared/limits'
import { Button } from '@/shared/ui/Button'

interface UploadZoneProps {
  selectedFiles: File[]
  fileInputRef: RefObject<HTMLInputElement | null>
  disabled: boolean
  onAddFiles: (files: File[]) => void
  onRemoveFile: (fileName: string) => void
  onUpload: () => void
}

/** Dashed drop area + selection chips + upload button. The page decides what a valid selection is. */
export function UploadZone({
  selectedFiles,
  fileInputRef,
  disabled,
  onAddFiles,
  onRemoveFile,
  onUpload,
}: UploadZoneProps) {
  const [isDragOver, setIsDragOver] = useState(false)
  const totalBytes = selectedFiles.reduce((sum, file) => sum + file.size, 0)
  const isOverLimit = totalBytes > maxUploadBatchBytes

  function handleDrop(dropEvent: DragEvent<HTMLButtonElement>) {
    dropEvent.preventDefault()
    setIsDragOver(false)
    if (!disabled) {
      onAddFiles([...dropEvent.dataTransfer.files])
    }
  }

  return (
    <section className="flex flex-col gap-4">
      <input
        ref={fileInputRef}
        type="file"
        accept="application/pdf,.pdf"
        multiple
        hidden
        onChange={(changeEvent) => {
          onAddFiles([...(changeEvent.target.files ?? [])])
          changeEvent.target.value = ''
        }}
      />
      <button
        type="button"
        disabled={disabled}
        onClick={() => {
          fileInputRef.current?.click()
        }}
        onDragOver={(dragEvent) => {
          dragEvent.preventDefault()
          setIsDragOver(true)
        }}
        onDragLeave={() => {
          setIsDragOver(false)
        }}
        onDrop={handleDrop}
        className={`flex cursor-pointer flex-col items-center gap-2 rounded-lg border-2 border-dashed px-6 py-10 text-center transition-colors disabled:cursor-not-allowed disabled:opacity-50 ${isDragOver ? 'border-accent bg-accent/5' : 'border-primary/60 hover:border-primary hover:bg-primary/5'}`}
      >
        <CloudUpload size={44} className="text-primary" aria-hidden="true" />
        <span className="text-h3 text-on-background">{es.documents.dropTitle}</span>
        <span className="text-caption text-on-surface">{es.documents.dropSubtitle}</span>
        <span className="text-label text-on-surface-muted">{es.documents.dropHint}</span>
      </button>

      {selectedFiles.length > 0 ? (
        <div className="flex flex-col gap-3">
          <ul className="flex flex-wrap gap-2">
            {selectedFiles.map((file) => (
              <li
                key={file.name}
                className="flex items-center gap-2 rounded-lg border border-outline-subtle bg-surface py-1.5 pr-1.5 pl-2"
              >
                <span className="rounded-sm bg-error/15 px-1.5 py-0.5 text-[10px] font-bold text-error">
                  {es.documents.pdfTile}
                </span>
                <span className="max-w-56 truncate text-caption text-on-surface" title={file.name}>
                  {file.name}
                </span>
                <span className="text-label text-on-surface-muted">{formatFileSize(file.size)}</span>
                <button
                  type="button"
                  onClick={() => {
                    onRemoveFile(file.name)
                  }}
                  aria-label={es.documents.removeFile(file.name)}
                  className="cursor-pointer rounded-sm p-1 text-on-surface-muted hover:text-on-surface"
                >
                  <X size={14} aria-hidden="true" />
                </button>
              </li>
            ))}
          </ul>
          <div className="flex flex-wrap items-center justify-between gap-3">
            <span className={`text-caption ${isOverLimit ? 'text-error' : 'text-on-surface-muted'}`}>
              {isOverLimit
                ? es.documents.overLimit
                : es.documents.selectedTotal(formatFileSize(totalBytes), formatFileSize(maxUploadBatchBytes))}
            </span>
            <Button icon={Upload} onClick={onUpload} disabled={disabled || isOverLimit}>
              {es.documents.uploadSelected(selectedFiles.length)}
            </Button>
          </div>
        </div>
      ) : null}
    </section>
  )
}
