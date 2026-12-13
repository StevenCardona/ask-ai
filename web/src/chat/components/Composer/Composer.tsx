import { SendHorizontal, Square } from 'lucide-react'
import { useEffect, useRef, type KeyboardEvent, type ReactNode } from 'react'
import { es } from '@/i18n/es'
import { maxQuestionChars } from '@/shared/constants/limits'

interface ComposerProps {
  value: string
  isStreaming: boolean
  onChange: (value: string) => void
  onSend: () => void
  onStop: () => void
  /** Optional control next to the counter (the dictation mic). */
  micButton?: ReactNode
  /** Optional line inside the box, under the text (what the dictation is doing). */
  activity?: ReactNode
  /** Replaces the default placeholder (e.g. while listening). */
  placeholder?: string
  /** When set, sending is not possible and this explains why (e.g. dictation still writing). */
  sendBlockedReason?: string | null
}

const maxTextareaHeight = 200

/** Text box + send button (stop while the assistant answers). Enter sends, Shift+Enter makes a new line. */
export function Composer({
  value,
  isStreaming,
  onChange,
  onSend,
  onStop,
  micButton,
  activity,
  placeholder = es.chat.placeholder,
  sendBlockedReason = null,
}: ComposerProps) {
  const textareaRef = useRef<HTMLTextAreaElement>(null)
  const canSend = value.trim().length > 0 && !isStreaming && sendBlockedReason === null

  // Grow with the text up to a few lines, then scroll inside.
  useEffect(() => {
    const textarea = textareaRef.current
    if (textarea !== null) {
      textarea.style.height = 'auto'
      textarea.style.height = `${Math.min(textarea.scrollHeight, maxTextareaHeight)}px`
    }
  }, [value])

  function handleKeyDown(keyboardEvent: KeyboardEvent<HTMLTextAreaElement>) {
    if (keyboardEvent.key === 'Enter' && !keyboardEvent.shiftKey && !keyboardEvent.nativeEvent.isComposing) {
      keyboardEvent.preventDefault()
      if (canSend) {
        onSend()
      }
    }
  }

  return (
    <div className="rounded-xl border border-outline-subtle bg-surface focus-within:border-accent">
      <div className="flex items-end gap-2 p-2 pl-4">
        <textarea
          ref={textareaRef}
          value={value}
          rows={1}
          maxLength={maxQuestionChars}
          placeholder={placeholder}
          aria-label={es.chat.inputLabel}
          onChange={(changeEvent) => {
            onChange(changeEvent.target.value)
          }}
          onKeyDown={handleKeyDown}
          className="max-h-50 min-h-10 flex-1 resize-none bg-transparent py-2 text-body text-on-surface placeholder:text-on-surface-muted focus:outline-none"
        />
        {micButton}
        <span className="mb-2.5 shrink-0 text-label text-on-surface-muted" aria-hidden="true">
          {es.chat.characterCount(value.length, maxQuestionChars)}
        </span>
        {isStreaming ? (
          <button
            type="button"
            onClick={onStop}
            aria-label={es.chat.stop}
            title={es.chat.stop}
            className="flex size-10 shrink-0 cursor-pointer items-center justify-center rounded-pill bg-surface-elevated text-on-surface transition-colors hover:bg-outline"
          >
            <Square size={16} fill="currentColor" aria-hidden="true" />
          </button>
        ) : (
          <button
            type="button"
            onClick={onSend}
            disabled={!canSend}
            aria-label={es.chat.send}
            title={sendBlockedReason ?? es.chat.send}
            className="flex size-10 shrink-0 cursor-pointer items-center justify-center rounded-pill bg-primary text-on-primary transition-colors hover:bg-primary/90 disabled:cursor-not-allowed disabled:opacity-40"
          >
            <SendHorizontal size={18} aria-hidden="true" />
          </button>
        )}
      </div>
      {activity}
    </div>
  )
}
