import { CircleAlert, TriangleAlert } from 'lucide-react'
import type { ReactNode } from 'react'

interface AlertProps {
  tone?: 'error' | 'warning'
  children: ReactNode
}

/** Inline message box for errors and warnings (backend `detail` or app texts). */
export function Alert({ tone = 'error', children }: AlertProps) {
  const Icon = tone === 'error' ? CircleAlert : TriangleAlert
  return (
    <div
      role="alert"
      className={`flex items-start gap-2 rounded-lg border p-3 text-caption text-on-surface ${tone === 'error' ? 'border-error/40 bg-error-container/40' : 'border-warning/40 bg-warning/10'}`}
    >
      <Icon
        size={18}
        className={`mt-0.5 shrink-0 ${tone === 'error' ? 'text-error' : 'text-warning'}`}
        aria-hidden="true"
      />
      <div>{children}</div>
    </div>
  )
}
