import { Logo } from './Logo'

interface LoadingDotsProps {
  /** Current step, e.g. "Buscando en los documentos…". */
  label?: string
}

const dotDelays = ['0ms', '160ms', '320ms']

/** The chat "thinking" state: pulsing logo mark + 3 animated dots + the step label. */
export function LoadingDots({ label }: LoadingDotsProps) {
  return (
    <div className="flex items-center gap-3" role="status" aria-live="polite">
      <Logo variant="mark" height={36} decorative className="animate-pulse-soft" />
      <div className="flex items-center gap-1" aria-hidden="true">
        {dotDelays.map((delay) => (
          <span key={delay} className="size-2 animate-dot rounded-pill bg-accent" style={{ animationDelay: delay }} />
        ))}
      </div>
      {label ? <span className="text-caption text-on-surface-muted">{label}</span> : null}
    </div>
  )
}
