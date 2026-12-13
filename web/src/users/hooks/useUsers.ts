import { useQuery } from '@tanstack/react-query'
import { usersApi } from '../apis/usersApi'
import { usersQueryKey } from './usersQueryKeys'

export function useUsers() {
  return useQuery({
    queryKey: usersQueryKey,
    queryFn: () => {
      return usersApi.getUsers()
    },
  })
}
