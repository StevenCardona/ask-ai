import type { ReactNode } from 'react'

interface PageHeaderProps {
  title: string
  subtitle?: string
  /** Buttons on the right, e.g. "Subir PDF". */
  actions?: ReactNode
}

/** Title block of an admin page. */
export function PageHeader({ title, subtitle, actions }: PageHeaderProps) {
  return (
    <header className="flex flex-wrap items-start justify-between gap-4">
      <div>
        <h1 className="text-h2 text-on-background">{title}</h1>
        {subtitle ? <p className="mt-1 text-caption text-on-surface-muted">{subtitle}</p> : null}
      </div>
      {actions}
    </header>
  )
}
