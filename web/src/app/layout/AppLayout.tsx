import { Outlet } from 'react-router'
import { useCurrentUser } from '@/auth/hooks/useCurrentUser'
import { useLogout } from '@/auth/hooks/useLogout'
import { Header } from './Header'

/** Shell of every page behind the session (smart): header with the user + the routed page. */
export function AppLayout() {
  const currentUserQuery = useCurrentUser()
  const logoutMutation = useLogout()
  const currentUser = currentUserQuery.data

  return (
    <div className="flex min-h-dvh flex-col">
      {currentUser ? (
        <Header
          user={currentUser}
          isLoggingOut={logoutMutation.isPending}
          onLogout={() => {
            logoutMutation.mutate()
          }}
        />
      ) : null}
      <main className="flex flex-1 flex-col">
        <Outlet />
      </main>
    </div>
  )
}
