import { Mic, MicOff } from 'lucide-react'
import { es } from '@/i18n/es'
import type { DictationStatus } from '../models/dictation'

interface MicButtonProps {
  status: DictationStatus
  onToggle: () => void
}

/** Starts / stops listening. Red and pulsing while it listens. */
export function MicButton({ status, onToggle }: MicButtonProps) {
  const isListening = status === 'listening'
  return (
    <button
      type="button"
      onClick={onToggle}
      aria-pressed={isListening}
      aria-label={isListening ? es.dictation.stop : es.dictation.start}
      title={es.dictation.withShortcut(isListening ? es.dictation.stop : es.dictation.start)}
      aria-keyshortcuts="Control+D"
      className={`flex size-10 shrink-0 cursor-pointer items-center justify-center rounded-pill transition-colors ${isListening ? 'animate-pulse-soft bg-error text-on-primary' : 'text-on-surface-muted hover:bg-surface-elevated hover:text-on-surface'}`}
    >
      {isListening ? <MicOff size={18} aria-hidden="true" /> : <Mic size={18} aria-hidden="true" />}
    </button>
  )
}
