import { es } from '@/i18n/es'
import { Spinner } from '@/shared/components/Spinner'
import type { DictationStatus as Status } from '../models/dictation'

interface DictationStatusProps {
  status: Status
  /** Current microphone level (RMS, 0..1). */
  level: number
}

const barCount = 5
/** Level that fills every bar; normal speech is around 0.05–0.2 RMS. */
const fullScaleLevel = 0.15

/** "Escuchando…" with level bars while listening; "Transcribiendo…" while the last phrases arrive. */
export function DictationStatus({ status, level }: DictationStatusProps) {
  if (status === 'idle') {
    return null
  }
  if (status === 'finishing') {
    return (
      <p className="mb-2 flex items-center gap-2 text-label text-on-surface-muted" role="status">
        <Spinner size={14} />
        {es.dictation.transcribing}
      </p>
    )
  }

  const litBars = Math.min(barCount, Math.round((level / fullScaleLevel) * barCount))
  return (
    <p className="mb-2 flex items-center gap-2 text-label text-error" role="status">
      <span className="flex h-4 items-end gap-0.5" aria-hidden="true">
        {Array.from({ length: barCount }, (_value, barIndex) => (
          <span
            key={barIndex}
            className={`w-1 rounded-pill transition-[height] duration-100 ${barIndex < litBars ? 'bg-error' : 'bg-outline'}`}
            style={{ height: `${4 + barIndex * 3}px` }}
          />
        ))}
      </span>
      {es.dictation.listening}
    </p>
  )
}
