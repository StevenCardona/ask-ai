import { Upload } from 'lucide-react'
import { es } from '@/i18n/es'
import { Button } from '@/shared/components/Button'
import { maxUploadBatchBytes } from '@/shared/constants/limits'
import { formatFileSize } from '@/shared/utils/format'
import { SelectedFileChip } from './SelectedFileChip'

interface SelectedFilesProps {
  files: File[]
  disabled: boolean
  onRemove: (fileName: string) => void
  onUpload: () => void
}

/** The batch about to be sent: chips, total against the 50 MB limit and the upload button. */
export function SelectedFiles({ files, disabled, onRemove, onUpload }: SelectedFilesProps) {
  const totalBytes = files.reduce((sum, file) => sum + file.size, 0)
  const isOverLimit = totalBytes > maxUploadBatchBytes

  return (
    <div className="flex flex-col gap-3">
      <ul className="flex flex-wrap gap-2">
        {files.map((file) => (
          <SelectedFileChip
            key={file.name}
            file={file}
            onRemove={() => {
              onRemove(file.name)
            }}
          />
        ))}
      </ul>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <span className={`text-caption ${isOverLimit ? 'text-error' : 'text-on-surface-muted'}`}>
          {isOverLimit
            ? es.documents.overLimit
            : es.documents.selectedTotal(formatFileSize(totalBytes), formatFileSize(maxUploadBatchBytes))}
        </span>
        <Button icon={Upload} onClick={onUpload} disabled={disabled || isOverLimit}>
          {es.documents.uploadSelected(files.length)}
        </Button>
      </div>
    </div>
  )
}
