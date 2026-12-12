import { useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import { ApiError, request } from '@/shared/api/apiClient'

export type UserRole = 'Admin' | 'User'

/** The logged-in user (`POST /api/auth/login`, `GET /api/auth/me`). */
export interface SessionUser {
  id: string
  fullName: string
  email: string
  role: UserRole
}

export interface LoginInput {
  email: string
  password: string
}

export const currentUserQueryKey = ['currentUser'] as const

/** `null` when there is no session: a `401` here is an answer, not an error. */
async function fetchCurrentUser(): Promise<SessionUser | null> {
  try {
    return await request<SessionUser>('/api/auth/me')
  } catch (requestError) {
    if (requestError instanceof ApiError && requestError.status === 401) {
      return null
    }
    throw requestError
  }
}

export function useCurrentUser() {
  return useQuery({
    queryKey: currentUserQueryKey,
    queryFn: fetchCurrentUser,
    staleTime: Infinity,
  })
}

export function useLogin() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (loginInput: LoginInput) => {
      return request<SessionUser>('/api/auth/login', { method: 'POST', body: loginInput })
    },
    onSuccess: (sessionUser) => {
      queryClient.setQueryData(currentUserQueryKey, sessionUser)
    },
  })
}

export function useLogout() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => {
      return request<void>('/api/auth/logout', { method: 'POST' })
    },
    onSettled: () => {
      endSession(queryClient)
    },
  })
}

/** Any `401` means the session is over (expired, logged out, user deactivated): the guards send the person to `/login`. */
export function clearSessionOnUnauthorized(queryClient: QueryClient, error: unknown): void {
  if (error instanceof ApiError && error.status === 401) {
    endSession(queryClient)
  }
}

function endSession(queryClient: QueryClient): void {
  queryClient.removeQueries({
    predicate: (query) => {
      return query.queryKey[0] !== currentUserQueryKey[0]
    },
  })
  queryClient.setQueryData(currentUserQueryKey, null)
}
