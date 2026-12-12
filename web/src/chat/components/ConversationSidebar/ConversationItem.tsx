import { Pencil, Trash2 } from 'lucide-react'
import { NavLink } from 'react-router'
import { es } from '@/i18n/es'
import type { Conversation } from '../../models/chat'

interface ConversationItemProps {
  conversation: Conversation
  onEdit: () => void
  onDelete: () => void
}

/** One chat of the history: title, tags, and edit / delete (always visible on touch screens, on hover on desktop). */
export function ConversationItem({ conversation, onEdit, onDelete }: ConversationItemProps) {
  return (
    <li className="group relative">
      <NavLink
        to={`/chat/${conversation.id}`}
        className={({ isActive }) => {
          return `block rounded-lg py-2 pr-18 pl-3 transition-colors lg:pr-3 lg:group-focus-within:pr-18 lg:group-hover:pr-18 ${isActive ? 'bg-primary/15' : 'hover:bg-surface-elevated'}`
        }}
      >
        {({ isActive }) => (
          <>
            <span className={`block truncate text-caption ${isActive ? 'text-primary' : 'text-on-surface'}`}>
              {conversation.title}
            </span>
            {conversation.tags.length > 0 ? (
              <span className="mt-0.5 block truncate text-label text-on-surface-muted">
                {conversation.tags.join(' · ')}
              </span>
            ) : null}
          </>
        )}
      </NavLink>
      <div className="absolute top-1.5 right-1.5 flex gap-0.5 lg:opacity-0 lg:group-focus-within:opacity-100 lg:group-hover:opacity-100">
        <button
          type="button"
          onClick={onEdit}
          aria-label={es.history.editChatLabel(conversation.title)}
          title={es.history.editChat}
          className="flex size-7 cursor-pointer items-center justify-center rounded-md text-on-surface-muted hover:bg-surface hover:text-on-surface"
        >
          <Pencil size={14} aria-hidden="true" />
        </button>
        <button
          type="button"
          onClick={onDelete}
          aria-label={es.history.deleteChatLabel(conversation.title)}
          title={es.history.deleteChatConfirm}
          className="flex size-7 cursor-pointer items-center justify-center rounded-md text-on-surface-muted hover:bg-error/15 hover:text-error"
        >
          <Trash2 size={14} aria-hidden="true" />
        </button>
      </div>
    </li>
  )
}
