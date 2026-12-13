import { useMutation, useQueryClient } from '@tanstack/react-query'
import { authApi } from '../apis/authApi'
import { endSession } from '../utils/session'

/** Logs out; the session cache is cleared even if the call fails, so the guards send the person to `/login`. */
export function useLogout() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => {
      return authApi.logout()
    },
    onSettled: () => {
      endSession(queryClient)
    },
  })
}
