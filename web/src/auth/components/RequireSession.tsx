import { RotateCcw } from 'lucide-react'
import { Navigate, Outlet, useLocation } from 'react-router'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { Alert } from '@/shared/components/Alert'
import { Button } from '@/shared/components/Button'
import { Logo } from '@/shared/components/Logo'
import { Spinner } from '@/shared/components/Spinner'
import { useCurrentUser } from '../hooks/useCurrentUser'

/**
 * Route guard (smart by nature): only logged-in people pass; others go to `/login`, which brings them back.
 * If the session cannot be checked (server unreachable, 500) it says so instead of sending them to the login.
 */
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

  if (currentUserQuery.isError) {
    return (
      <div className="flex min-h-dvh flex-col items-center justify-center gap-6 px-page-x">
        <Logo height={40} />
        <div className="w-full max-w-md">
          <Alert>
            {currentUserQuery.error instanceof ApiError ? currentUserQuery.error.detail : es.errors.network}
          </Alert>
        </div>
        <Button
          variant="secondary"
          icon={RotateCcw}
          loading={currentUserQuery.isFetching}
          onClick={() => {
            void currentUserQuery.refetch()
          }}
        >
          {es.common.retry}
        </Button>
      </div>
    )
  }

  if (!currentUserQuery.data) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  return <Outlet />
}
