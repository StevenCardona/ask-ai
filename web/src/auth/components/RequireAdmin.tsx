import { Navigate, Outlet } from 'react-router'
import { useCurrentUser } from '../hooks/useCurrentUser'

/** Route guard (smart by nature) for admin routes; a User is sent to the chat (the API answers 403 anyway). */
export function RequireAdmin() {
  const currentUserQuery = useCurrentUser()

  if (currentUserQuery.data?.role !== 'Admin') {
    return <Navigate to="/chat" replace />
  }

  return <Outlet />
}
