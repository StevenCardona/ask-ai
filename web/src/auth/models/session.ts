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
