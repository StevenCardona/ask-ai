import { useMutation, useQueryClient } from '@tanstack/react-query'
import { authApi } from '../apis/authApi'
import type { LoginInput } from '../models/session'
import { currentUserQueryKey } from './authQueryKeys'

/** Logs in and puts the returned user in the session cache (no extra `auth/me` call). */
export function useLogin() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (loginInput: LoginInput) => {
      return authApi.login(loginInput)
    },
    onSuccess: (sessionUser) => {
      queryClient.setQueryData(currentUserQueryKey, sessionUser)
    },
  })
}
