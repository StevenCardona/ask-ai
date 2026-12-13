import { httpClient } from '@/shared/api/httpClient'
import type { LoginInput, SessionUser } from '../models/session'

/** Auth endpoints (api-reference §4.1). */
export const authApi = {
  login(loginInput: LoginInput): Promise<SessionUser> {
    return httpClient.post<SessionUser>('/auth/login', loginInput)
  },

  logout(): Promise<void> {
    return httpClient.post<void>('/auth/logout')
  },

  getCurrentUser(): Promise<SessionUser> {
    return httpClient.get<SessionUser>('/auth/me')
  },
}
