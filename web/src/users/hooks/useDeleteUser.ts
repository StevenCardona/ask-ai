import { useMutation, useQueryClient } from '@tanstack/react-query'
import { usersApi } from '../apis/usersApi'
import { usersQueryKey } from './usersQueryKeys'

export function useDeleteUser() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (userId: string) => {
      return usersApi.deleteUser(userId)
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: usersQueryKey })
    },
  })
}
