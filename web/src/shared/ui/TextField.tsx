import type { LucideIcon } from 'lucide-react'
import { useId, type InputHTMLAttributes } from 'react'

interface TextFieldProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string
  /** Hide the label visually (it stays for screen readers), e.g. a search box with an icon. */
  hideLabel?: boolean
  icon?: LucideIcon
  error?: string
}

export function TextField({
  label,
  hideLabel = false,
  icon: Icon,
  error,
  className = '',
  ...inputProps
}: TextFieldProps) {
  const inputId = useId()
  const errorId = `${inputId}-error`

  return (
    <div className={`flex flex-col gap-1.5 ${className}`}>
      <label htmlFor={inputId} className={hideLabel ? 'sr-only' : 'text-label text-on-surface-muted'}>
        {label}
      </label>
      <div className="relative">
        {Icon ? (
          <Icon
            size={18}
            className="pointer-events-none absolute top-1/2 left-4 -translate-y-1/2 text-on-surface-muted"
            aria-hidden="true"
          />
        ) : null}
        <input
          id={inputId}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? errorId : undefined}
          className={`h-11 w-full rounded-lg border bg-surface px-4 text-on-surface placeholder:text-on-surface-muted focus:outline-none focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none ${Icon ? 'pl-11' : ''} ${error ? 'border-error' : 'border-outline-subtle'}`}
          {...inputProps}
        />
      </div>
      {error ? (
        <p id={errorId} className="text-label text-error">
          {error}
        </p>
      ) : null}
    </div>
  )
}
