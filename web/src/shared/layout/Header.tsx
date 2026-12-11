import { Link } from 'react-router'
import { Logo } from '@/shared/ui/Logo'

/** Top bar of every page except login. Navigation by role and the user menu arrive in FE-02. */
export function Header() {
  return (
    <header className="flex h-header-h shrink-0 items-center border-b border-outline-subtle bg-background px-page-x">
      <Link to="/chat" className="rounded-md">
        <Logo height={36} />
      </Link>
    </header>
  )
}
