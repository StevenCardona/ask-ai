import { httpClient } from '@/shared/api/httpClient'
import type { CreateUserInput, PortalUser, UpdateUserInput } from '../models/user'

/** Portal users endpoints, Admin only (api-reference §4.2). */
export const usersApi = {
  getUsers(): Promise<PortalUser[]> {
    return httpClient.get<PortalUser[]>('/users')
  },

  createUser(createUserInput: CreateUserInput): Promise<PortalUser> {
    return httpClient.post<PortalUser>('/users', createUserInput)
  },

  updateUser(userId: string, updateUserInput: UpdateUserInput): Promise<void> {
    return httpClient.put<void>(`/users/${userId}`, updateUserInput)
  },

  /** A deactivated user is logged out on its next request and cannot log in. */
  updateUserStatus(userId: string, isActive: boolean): Promise<void> {
    return httpClient.patch<void>(`/users/${userId}/status`, { isActive })
  },

  /** Permanent: the user and all its conversations. */
  deleteUser(userId: string): Promise<void> {
    return httpClient.delete<void>(`/users/${userId}`)
  },
}
