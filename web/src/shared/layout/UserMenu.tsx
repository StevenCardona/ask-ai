import { LogOut } from 'lucide-react'
import type { SessionUser } from '@/auth/authApi'
import { useLogout } from '@/auth/authApi'
import { es } from '@/i18n/es'
import { getInitials } from './initials'

/** Right side of the header: initials avatar, name, small role and the logout button. */
export function UserMenu({ user }: { user: SessionUser }) {
  const logoutMutation = useLogout()

  return (
    <div className="flex items-center gap-3">
      <span
        className="flex size-9 shrink-0 items-center justify-center rounded-pill bg-primary text-label text-on-primary"
        aria-hidden="true"
      >
        {getInitials(user.fullName)}
      </span>
      <div className="hidden min-w-0 flex-col sm:flex">
        <span className="truncate text-caption font-medium text-on-surface">{user.fullName}</span>
        <span className="text-label text-on-surface-muted">{es.session.roles[user.role]}</span>
      </div>
      <button
        type="button"
        onClick={() => {
          logoutMutation.mutate()
        }}
        disabled={logoutMutation.isPending}
        aria-label={es.session.logout}
        title={es.session.logout}
        className="ml-1 flex size-9 cursor-pointer items-center justify-center rounded-md text-on-surface-muted transition-colors hover:bg-surface hover:text-error disabled:opacity-50"
      >
        <LogOut size={18} aria-hidden="true" />
      </button>
    </div>
  )
}
