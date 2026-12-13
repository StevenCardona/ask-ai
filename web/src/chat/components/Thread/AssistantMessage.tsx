import { RotateCcw } from 'lucide-react'
import { es } from '@/i18n/es'
import { Button } from '@/shared/components/Button'
import { LoadingDots } from '@/shared/components/LoadingDots'
import { Logo } from '@/shared/components/Logo'
import { formatDuration } from '@/shared/utils/format'

type AssistantMessageProps =
  | { state: 'thinking'; stepText: string }
  | { state: 'streaming'; content: string; stepText: string }
  | { state: 'answered'; content: string; durationMs: number | null }
  | { state: 'failed'; errorMessage: string; onRetry: () => void }

/** The assistant's turn: thinking dots, the answer as it arrives, the final answer with its time, or an error. */
export function AssistantMessage(assistantMessageProps: AssistantMessageProps) {
  if (assistantMessageProps.state === 'thinking') {
    return (
      <li>
        <LoadingDots label={assistantMessageProps.stepText} />
      </li>
    )
  }

  return (
    <li className="flex items-start gap-3">
      <Logo variant="mark" height={32} className="mt-0.5 shrink-0" />
      <div className="min-w-0 flex-1">
        {assistantMessageProps.state === 'failed' ? (
          <div className="flex flex-col items-start gap-3 rounded-xl rounded-tl-sm border border-error/40 bg-error-container/30 px-4 py-3">
            <p className="text-body text-on-surface">{assistantMessageProps.errorMessage}</p>
            <Button variant="secondary" icon={RotateCcw} onClick={assistantMessageProps.onRetry}>
              {es.common.retry}
            </Button>
          </div>
        ) : (
          <div className="rounded-xl rounded-tl-sm border border-outline-subtle bg-surface px-4 py-3">
            <p className="text-body wrap-anywhere whitespace-pre-wrap text-on-surface">
              {assistantMessageProps.content}
              {assistantMessageProps.state === 'streaming' ? (
                <span
                  className="ml-0.5 inline-block h-4 w-1.5 animate-pulse bg-accent align-middle"
                  aria-hidden="true"
                />
              ) : null}
            </p>
          </div>
        )}
        {assistantMessageProps.state === 'streaming' ? (
          <p className="mt-2 text-label text-on-surface-muted">{assistantMessageProps.stepText}</p>
        ) : null}
        {assistantMessageProps.state === 'answered' && assistantMessageProps.durationMs !== null ? (
          <p className="mt-2 text-label text-on-surface-muted">
            {es.chat.answeredIn(formatDuration(assistantMessageProps.durationMs))}
          </p>
        ) : null}
      </div>
    </li>
  )
}
