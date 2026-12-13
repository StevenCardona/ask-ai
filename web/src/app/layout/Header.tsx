import { FileText, MessageSquare, Users, type LucideIcon } from 'lucide-react'
import { Link, NavLink } from 'react-router'
import type { SessionUser } from '@/auth/models/session'
import { es } from '@/i18n/es'
import { Logo } from '@/shared/components/Logo'
import { UserMenu } from './UserMenu'

interface NavigationItem {
  path: string
  label: string
  icon: LucideIcon
}

const adminNavigation: NavigationItem[] = [
  { path: '/chat', label: es.nav.chat, icon: MessageSquare },
  { path: '/admin/documents', label: es.nav.documents, icon: FileText },
  { path: '/admin/users', label: es.nav.users, icon: Users },
]

interface HeaderProps {
  user: SessionUser
  isLoggingOut: boolean
  onLogout: () => void
}

/** Logo, navigation (Admin only: a User has only the chat) and the user block. */
export function Header({ user, isLoggingOut, onLogout }: HeaderProps) {
  return (
    <header className="flex h-header-h shrink-0 items-center gap-2 border-b border-outline-subtle bg-background px-4 sm:gap-4 sm:px-page-x">
      <Link to="/chat" className="shrink-0 rounded-md">
        <Logo height={36} />
      </Link>

      {user.role === 'Admin' ? (
        <nav aria-label={es.nav.label} className="flex items-center gap-0.5 sm:ml-6 sm:gap-1">
          {adminNavigation.map((navigationItem) => (
            <NavLink
              key={navigationItem.path}
              to={navigationItem.path}
              aria-label={navigationItem.label}
              className={({ isActive }) => {
                return `flex h-10 items-center gap-2 rounded-lg px-2.5 text-caption sm:px-3 font-medium transition-colors ${isActive ? 'bg-primary/15 text-primary' : 'text-on-surface-muted hover:bg-surface hover:text-on-surface'}`
              }}
            >
              <navigationItem.icon size={18} aria-hidden="true" />
              <span className="hidden md:inline">{navigationItem.label}</span>
            </NavLink>
          ))}
        </nav>
      ) : null}

      <div className="ml-auto">
        <UserMenu user={user} isLoggingOut={isLoggingOut} onLogout={onLogout} />
      </div>
    </header>
  )
}
