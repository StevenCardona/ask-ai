import { CloudUpload } from 'lucide-react'
import { useState, type DragEvent, type RefObject } from 'react'
import { es } from '@/i18n/es'

interface UploadZoneProps {
  fileInputRef: RefObject<HTMLInputElement | null>
  disabled: boolean
  onFilesSelected: (files: File[]) => void
}

/** Dashed drop area; click opens the file picker. Reports every file chosen; the page decides what is valid. */
export function UploadZone({ fileInputRef, disabled, onFilesSelected }: UploadZoneProps) {
  const [isDragOver, setIsDragOver] = useState(false)

  function handleDrop(dropEvent: DragEvent<HTMLButtonElement>) {
    dropEvent.preventDefault()
    setIsDragOver(false)
    if (!disabled) {
      onFilesSelected([...dropEvent.dataTransfer.files])
    }
  }

  return (
    <>
      <input
        ref={fileInputRef}
        type="file"
        accept="application/pdf,.pdf"
        multiple
        hidden
        onChange={(changeEvent) => {
          onFilesSelected([...(changeEvent.target.files ?? [])])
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
    </>
  )
}
