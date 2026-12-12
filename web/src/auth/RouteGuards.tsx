import { Navigate, Outlet, useLocation } from 'react-router'
import { Spinner } from '@/shared/ui/Spinner'
import { useCurrentUser } from './authApi'

/** Lets through only logged-in people; others go to `/login`, which brings them back here after logging in. */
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

/** Admin-only routes; a User is sent to the chat (the API answers 403 anyway). */
export function RequireAdmin() {
  const currentUserQuery = useCurrentUser()

  if (currentUserQuery.data?.role !== 'Admin') {
    return <Navigate to="/chat" replace />
  }

  return <Outlet />
}
