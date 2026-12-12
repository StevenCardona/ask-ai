import type { ReactNode } from 'react'
import { es } from '@/i18n/es'

/** Table shell with the column headers; the page composes one `DocumentRow` per document. */
export function DocumentsTable({ children }: { children: ReactNode }) {
  return (
    <div className="overflow-x-auto rounded-xl border border-outline-subtle">
      <table className="w-full min-w-160 text-left text-caption">
        <thead className="bg-surface/60 text-label text-on-surface-muted">
          <tr>
            <th className="px-4 py-3 font-medium">{es.documents.columns.name}</th>
            <th className="px-4 py-3 font-medium">{es.documents.columns.size}</th>
            <th className="px-4 py-3 font-medium">{es.documents.columns.pages}</th>
            <th className="px-4 py-3 font-medium">{es.documents.columns.ocr}</th>
            <th className="px-4 py-3 font-medium">{es.documents.columns.date}</th>
            <th className="px-4 py-3 font-medium">
              <span className="sr-only">{es.documents.columns.actions}</span>
            </th>
          </tr>
        </thead>
        <tbody>{children}</tbody>
      </table>
    </div>
  )
}
