import { X } from 'lucide-react'
import { es } from '@/i18n/es'
import { formatFileSize } from '@/shared/utils/format'

interface SelectedFileChipProps {
  file: File
  onRemove: () => void
}

export function SelectedFileChip({ file, onRemove }: SelectedFileChipProps) {
  return (
    <li className="flex items-center gap-2 rounded-lg border border-outline-subtle bg-surface py-1.5 pr-1.5 pl-2">
      <span className="rounded-sm bg-error/15 px-1.5 py-0.5 text-[10px] font-bold text-error">
        {es.documents.pdfTile}
      </span>
      <span className="max-w-56 truncate text-caption text-on-surface" title={file.name}>
        {file.name}
      </span>
      <span className="text-label text-on-surface-muted">{formatFileSize(file.size)}</span>
      <button
        type="button"
        onClick={onRemove}
        aria-label={es.documents.removeFile(file.name)}
        className="cursor-pointer rounded-sm p-1 text-on-surface-muted hover:text-on-surface"
      >
        <X size={14} aria-hidden="true" />
      </button>
    </li>
  )
}
