import type { QueryClient } from '@tanstack/react-query'
import { ApiError } from '@/shared/api/apiError'
import { currentUserQueryKey } from '../hooks/authQueryKeys'

/** Forgets the user and every cached server data. */
export function endSession(queryClient: QueryClient): void {
  queryClient.removeQueries({
    predicate: (query) => {
      return query.queryKey[0] !== currentUserQueryKey[0]
    },
  })
  queryClient.setQueryData(currentUserQueryKey, null)
}

/** Any `401` means the session is over (expired, logged out, user deactivated): the guards send the person to `/login`. */
export function clearSessionOnUnauthorized(queryClient: QueryClient, error: unknown): void {
  if (error instanceof ApiError && error.status === 401) {
    endSession(queryClient)
  }
}
