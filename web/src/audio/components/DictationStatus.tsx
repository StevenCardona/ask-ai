import { es } from '@/i18n/es'
import type { DictationStatus as Status } from '../models/dictation'
import { formatClock } from '../utils/clock'

interface DictationStatusProps {
  status: Status
  isSpeaking: boolean
  /** Current microphone level (RMS, 0..1). */
  level: number
  elapsedSeconds: number
  pendingPhrases: number
}

const barCount = 5
/** Level that fills every bar; normal speech is around 0.05–0.2 RMS. */
const fullScaleLevel = 0.15
const typingDotDelays = ['0ms', '160ms', '320ms']

/**
 * Line inside the composer while dictating: clock + level bars + "Escuchando… / Te escucho…", and a typing
 * animation while phrases are being written into the box.
 */
export function DictationStatus({ status, isSpeaking, level, elapsedSeconds, pendingPhrases }: DictationStatusProps) {
  if (status === 'idle') {
    return null
  }
  const litBars = Math.min(barCount, Math.round((level / fullScaleLevel) * barCount))

  return (
    <div
      className="flex flex-wrap items-center gap-x-4 gap-y-1 border-t border-outline-subtle px-4 py-2 text-label"
      role="status"
    >
      {status === 'listening' ? (
        <span className="flex items-center gap-2 text-error">
          <span className="size-2 animate-pulse rounded-pill bg-error" aria-hidden="true" />
          <span className="font-medium tabular-nums" aria-label={es.dictation.elapsed(formatClock(elapsedSeconds))}>
            {formatClock(elapsedSeconds)}
          </span>
          <span className="flex h-4 items-end gap-0.5" aria-hidden="true">
            {Array.from({ length: barCount }, (_value, barIndex) => (
              <span
                key={barIndex}
                className={`w-1 rounded-pill transition-[height] duration-100 ${barIndex < litBars ? 'bg-error' : 'bg-outline'}`}
                style={{ height: `${4 + barIndex * 3}px` }}
              />
            ))}
          </span>
          {isSpeaking ? es.dictation.speaking : es.dictation.listening}
        </span>
      ) : null}
      {pendingPhrases > 0 ? (
        <span className="flex items-center gap-2 text-accent">
          <span className="flex items-center gap-1" aria-hidden="true">
            {typingDotDelays.map((delay) => (
              <span
                key={delay}
                className="size-1.5 animate-dot rounded-pill bg-accent"
                style={{ animationDelay: delay }}
              />
            ))}
          </span>
          {es.dictation.transcribing}
        </span>
      ) : null}
    </div>
  )
}
