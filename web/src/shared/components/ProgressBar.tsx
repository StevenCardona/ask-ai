interface ProgressBarProps {
  /** From 0 to 1. */
  value: number
  label: string
}

export function ProgressBar({ value, label }: ProgressBarProps) {
  const percent = Math.round(Math.min(Math.max(value, 0), 1) * 100)

  return (
    <div
      role="progressbar"
      aria-label={label}
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={percent}
      className="h-2 w-full overflow-hidden rounded-pill bg-surface-elevated"
    >
      <div className="h-full rounded-pill bg-accent transition-[width] duration-300" style={{ width: `${percent}%` }} />
    </div>
  )
}
