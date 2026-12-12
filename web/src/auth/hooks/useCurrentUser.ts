import { useQuery } from '@tanstack/react-query'
import { ApiError } from '@/shared/api/apiError'
import { authApi } from '../apis/authApi'
import type { SessionUser } from '../models/session'
import { currentUserQueryKey } from './authQueryKeys'

/** Who is logged in; `null` when there is no session (a `401` here is an answer, not an error). */
export function useCurrentUser() {
  return useQuery({
    queryKey: currentUserQueryKey,
    queryFn: async (): Promise<SessionUser | null> => {
      try {
        return await authApi.getCurrentUser()
      } catch (requestError) {
        if (requestError instanceof ApiError && requestError.status === 401) {
          return null
        }
        throw requestError
      }
    },
    staleTime: Infinity,
  })
}
