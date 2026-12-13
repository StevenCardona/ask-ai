import type { ReactNode } from 'react'
import { es } from '@/i18n/es'

/** Table shell with the column headers; the page composes one `UserRow` per user. */
export function UsersTable({ children }: { children: ReactNode }) {
  return (
    <div className="relative overflow-x-auto rounded-xl border border-outline-subtle">
      <table className="w-full min-w-160 text-left text-caption">
        <thead className="bg-surface/60 text-label text-on-surface-muted">
          <tr>
            <th className="px-4 py-3 font-medium">{es.users.columns.name}</th>
            <th className="px-4 py-3 font-medium">{es.users.columns.phone}</th>
            <th className="px-4 py-3 font-medium">{es.users.columns.status}</th>
            <th className="px-4 py-3 font-medium">{es.users.columns.created}</th>
            <th className="px-4 py-3 font-medium">
              <span className="sr-only">{es.users.columns.actions}</span>
            </th>
          </tr>
        </thead>
        <tbody>{children}</tbody>
      </table>
    </div>
  )
}
