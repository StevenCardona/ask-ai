import type { ReactNode } from 'react'
import { es } from '@/i18n/es'

interface DocumentListProps {
  documentCount: number | undefined
  /** One `DocumentListItem` per document, or the loading / empty / error state. */
  children: ReactNode
}

/** Left panel "Tus documentos" with its own scroll; the page composes the items. */
export function DocumentList({ documentCount, children }: DocumentListProps) {
  return (
    <section className="flex min-h-0 flex-col">
      <h2 className="px-5 pt-6 pb-3 text-h3 text-on-background">
        {es.documents.listTitle}
        {documentCount === undefined ? null : (
          <span className="ml-2 text-caption text-on-surface-muted">({documentCount})</span>
        )}
      </h2>
      <div className="min-h-0 flex-1 overflow-y-auto px-3 pb-6">{children}</div>
    </section>
  )
}
