import { Navigate, Outlet, useLocation } from 'react-router'
import { Spinner } from '@/shared/components/Spinner'
import { useCurrentUser } from '../hooks/useCurrentUser'

/** Route guard (smart by nature): only logged-in people pass; others go to `/login`, which brings them back. */
export function RequireSession() {
  const location = useLocation()
  const currentUserQuery = useCurrentUser()

  if (currentUserQuery.isPending) {
    return (
      <div className="flex min-h-dvh items-center justify-center">
        <Spinner size={32} />
      </div>
    )
  }

  if (!currentUserQuery.data) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  return <Outlet />
}
