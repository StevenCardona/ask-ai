import { Mic } from 'lucide-react'
import type { KeyboardEvent, PointerEvent } from 'react'
import { es } from '@/i18n/es'
import type { DictationStatus } from '../models/dictation'

interface MicButtonProps {
  status: DictationStatus
  /** Recent microphone levels (RMS, 0..1), newest last. */
  levels: number[]
  onPressStart: () => void
  onPressEnd: () => void
}

const barCount = 5
/** Level that fills a bar; normal speech is around 0.05–0.2 RMS. */
const fullScaleLevel = 0.12
const transcribingDotDelays = ['0ms', '160ms', '320ms']

/**
 * Push to talk: listens while the button is held (mouse, touch, or Space / Enter), stops when released.
 * While listening it is filled blue and the bars on its left follow the voice (flat in silence).
 */
export function MicButton({ status, levels, onPressStart, onPressEnd }: MicButtonProps) {
  const isListening = status === 'listening'

  function handlePointerDown(pointerEvent: PointerEvent<HTMLButtonElement>) {
    pointerEvent.preventDefault()
    pointerEvent.currentTarget.setPointerCapture(pointerEvent.pointerId)
    onPressStart()
  }

  function handleKeyDown(keyboardEvent: KeyboardEvent<HTMLButtonElement>) {
    if ((keyboardEvent.key === ' ' || keyboardEvent.key === 'Enter') && !keyboardEvent.repeat) {
      keyboardEvent.preventDefault()
      onPressStart()
    }
  }

  function handleKeyUp(keyboardEvent: KeyboardEvent<HTMLButtonElement>) {
    if (keyboardEvent.key === ' ' || keyboardEvent.key === 'Enter') {
      keyboardEvent.preventDefault()
      onPressEnd()
    }
  }

  return (
    <div className="flex shrink-0 items-center gap-2">
      {isListening ? (
        <span className="flex items-center gap-2 text-label text-primary" role="status">
          <span className="flex h-5 items-center gap-0.5" aria-hidden="true">
            {Array.from({ length: barCount }, (_value, barIndex) => {
              const level = levels[barIndex] ?? 0
              return (
                <span
                  key={barIndex}
                  className="w-1 rounded-pill bg-primary transition-[height] duration-100"
                  style={{ height: `${3 + Math.min(1, level / fullScaleLevel) * 17}px` }}
                />
              )
            })}
          </span>
          {es.dictation.listening}
        </span>
      ) : null}
      {status === 'finishing' ? (
        <span className="flex items-center gap-2 text-label text-accent" role="status">
          <span className="flex items-center gap-1" aria-hidden="true">
            {transcribingDotDelays.map((delay) => (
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
      <button
        type="button"
        onPointerDown={handlePointerDown}
        onPointerUp={onPressEnd}
        onPointerCancel={onPressEnd}
        onKeyDown={handleKeyDown}
        onKeyUp={handleKeyUp}
        onContextMenu={(contextMenuEvent) => {
          contextMenuEvent.preventDefault()
        }}
        aria-pressed={isListening}
        aria-label={es.dictation.holdToTalk}
        aria-keyshortcuts="Control+D"
        title={es.dictation.holdToTalkHint}
        className={`flex size-10 shrink-0 cursor-pointer touch-none items-center justify-center rounded-pill transition-colors select-none ${isListening ? 'bg-primary text-on-primary' : 'text-on-surface-muted hover:bg-surface-elevated hover:text-on-surface'}`}
      >
        <Mic size={18} aria-hidden="true" />
      </button>
    </div>
  )
}
