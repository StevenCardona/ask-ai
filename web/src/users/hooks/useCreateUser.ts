import { useMutation, useQueryClient } from '@tanstack/react-query'
import { usersApi } from '../apis/usersApi'
import type { CreateUserInput } from '../models/user'
import { usersQueryKey } from './usersQueryKeys'

export function useCreateUser() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (createUserInput: CreateUserInput) => {
      return usersApi.createUser(createUserInput)
    },
    onSuccess: () => {
      return queryClient.invalidateQueries({ queryKey: usersQueryKey })
    },
  })
}
