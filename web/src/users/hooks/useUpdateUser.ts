import { useMutation, useQueryClient } from '@tanstack/react-query'
import { usersApi } from '../apis/usersApi'
import type { UpdateUserInput } from '../models/user'
import { usersQueryKey } from './usersQueryKeys'

interface UpdateUserVariables {
  userId: string
  input: UpdateUserInput
}

export function useUpdateUser() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ userId, input }: UpdateUserVariables) => {
      return usersApi.updateUser(userId, input)
    },
    onSuccess: () => {
      return queryClient.invalidateQueries({ queryKey: usersQueryKey })
    },
  })
}
