import { useMutation, useQueryClient } from '@tanstack/react-query'
import { usersApi } from '../apis/usersApi'
import { usersQueryKey } from './usersQueryKeys'

interface UpdateUserStatusVariables {
  userId: string
  isActive: boolean
}

export function useUpdateUserStatus() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ userId, isActive }: UpdateUserStatusVariables) => {
      return usersApi.updateUserStatus(userId, isActive)
    },
    onSettled: () => {
      return queryClient.invalidateQueries({ queryKey: usersQueryKey })
    },
  })
}
