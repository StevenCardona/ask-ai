import { Pencil, Trash2, UserCheck, UserX } from 'lucide-react'
import { es } from '@/i18n/es'
import { Badge } from '@/shared/components/Badge'
import { formatDate } from '@/shared/utils/format'
import type { PortalUser } from '../../models/user'

interface UserRowProps {
  user: PortalUser
  onEdit: () => void
  onToggleStatus: () => void
  onDelete: () => void
}

const iconButtonClasses =
  'inline-flex size-9 cursor-pointer items-center justify-center rounded-md text-on-surface-muted transition-colors'

/** One portal user: name + email, phone, status, created date and the row actions. */
export function UserRow({ user, onEdit, onToggleStatus, onDelete }: UserRowProps) {
  return (
    <tr className="border-t border-outline-subtle hover:bg-surface/40">
      <td className="px-4 py-3">
        <p className="font-medium wrap-anywhere text-on-surface">{user.fullName}</p>
        <p className="text-label wrap-anywhere text-on-surface-muted">{user.email}</p>
      </td>
      <td className="px-4 py-3 whitespace-nowrap text-on-surface-muted">{user.phoneNumber}</td>
      <td className="px-4 py-3">
        <Badge tone={user.isActive ? 'success' : 'neutral'}>
          {user.isActive ? es.users.active : es.users.inactive}
        </Badge>
      </td>
      <td className="px-4 py-3 whitespace-nowrap text-on-surface-muted">{formatDate(user.createdAt)}</td>
      <td className="px-4 py-3">
        <div className="flex justify-end gap-1">
          <button
            type="button"
            onClick={onEdit}
            aria-label={es.users.editLabel(user.fullName)}
            title={es.users.editTitle}
            className={`${iconButtonClasses} hover:bg-surface-elevated hover:text-on-surface`}
          >
            <Pencil size={17} aria-hidden="true" />
          </button>
          <button
            type="button"
            onClick={onToggleStatus}
            aria-label={user.isActive ? es.users.deactivateLabel(user.fullName) : es.users.activateLabel(user.fullName)}
            title={user.isActive ? es.users.deactivateConfirm : es.users.active}
            className={`${iconButtonClasses} ${user.isActive ? 'hover:bg-warning/15 hover:text-warning' : 'hover:bg-success/15 hover:text-success'}`}
          >
            {user.isActive ? <UserX size={17} aria-hidden="true" /> : <UserCheck size={17} aria-hidden="true" />}
          </button>
          <button
            type="button"
            onClick={onDelete}
            aria-label={es.users.deleteLabel(user.fullName)}
            title={es.users.deleteConfirm}
            className={`${iconButtonClasses} hover:bg-error/15 hover:text-error`}
          >
            <Trash2 size={17} aria-hidden="true" />
          </button>
        </div>
      </td>
    </tr>
  )
}
