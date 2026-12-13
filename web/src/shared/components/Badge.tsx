import type { ReactNode } from 'react'
import { Spinner } from './Spinner'

type BadgeTone = 'success' | 'processing' | 'warning' | 'error' | 'neutral'

interface BadgeProps {
  tone: BadgeTone
  children: ReactNode
}

const toneClasses: Record<BadgeTone, string> = {
  success: 'bg-success-container/60 text-success',
  processing: 'bg-surface-elevated text-on-surface',
  warning: 'bg-warning/15 text-warning',
  error: 'bg-error-container/60 text-error',
  neutral: 'bg-surface-elevated text-on-surface-muted',
}

/** Status pill: dot for final states, spinner while processing. */
export function Badge({ tone, children }: BadgeProps) {
  return (
    <span className={`inline-flex items-center gap-1.5 rounded-pill px-3 py-1 text-label ${toneClasses[tone]}`}>
      {tone === 'processing' ? (
        <Spinner size={12} />
      ) : tone === 'neutral' ? null : (
        <span className="size-2 rounded-pill bg-current" aria-hidden="true" />
      )}
      {children}
    </span>
  )
}
