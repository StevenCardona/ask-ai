import { Plus, Trash2, X } from 'lucide-react'
import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { es } from '@/i18n/es'
import { TagFilter } from './TagFilter'

interface ConversationSidebarProps {
  tags: string[]
  activeTag: string | null
  canDeleteAll: boolean
  onSelectTag: (tag: string | null) => void
  onDeleteAll: () => void
  /** Only in the drawer (small screens). */
  onClose?: () => void
  /** The `ConversationItem` list or its loading / empty / error state. */
  children: ReactNode
}

/** History panel: new chat, tag filter, the conversations and "delete all". */
export function ConversationSidebar({
  tags,
  activeTag,
  canDeleteAll,
  onSelectTag,
  onDeleteAll,
  onClose,
  children,
}: ConversationSidebarProps) {
  return (
    <nav aria-label={es.history.label} className="flex h-full w-full flex-col bg-surface">
      <div className="flex items-center gap-2 p-3">
        <Link
          to="/chat"
          className="flex h-10 flex-1 items-center gap-2 rounded-lg border border-outline px-3 text-caption font-medium text-on-surface transition-colors hover:bg-surface-elevated"
        >
          <Plus size={18} aria-hidden="true" />
          {es.history.newChat}
        </Link>
        {onClose ? (
          <button
            type="button"
            onClick={onClose}
            aria-label={es.history.closeChats}
            className="flex size-10 cursor-pointer items-center justify-center rounded-lg text-on-surface-muted hover:bg-surface-elevated hover:text-on-surface"
          >
            <X size={18} aria-hidden="true" />
          </button>
        ) : null}
      </div>

      {tags.length > 0 ? <TagFilter tags={tags} activeTag={activeTag} onSelectTag={onSelectTag} /> : null}

      <div className="min-h-0 flex-1 overflow-y-auto px-2 py-2">{children}</div>

      {canDeleteAll ? (
        <div className="border-t border-outline-subtle p-3">
          <button
            type="button"
            onClick={onDeleteAll}
            className="flex w-full cursor-pointer items-center gap-2 rounded-lg px-3 py-2 text-caption text-on-surface-muted transition-colors hover:bg-error/10 hover:text-error"
          >
            <Trash2 size={16} aria-hidden="true" />
            {es.history.deleteAll}
          </button>
        </div>
      ) : null}
    </nav>
  )
}
