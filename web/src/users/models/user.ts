/** A portal user (role `User`) as `GET /api/users` returns it. Admin accounts are never listed. */
export interface PortalUser {
  id: string
  fullName: string
  email: string
  phoneNumber: string
  isActive: boolean
  createdAt: string
  /** `null` until the first edit. */
  updatedAt: string | null
}

export interface CreateUserInput {
  fullName: string
  email: string
  password: string
  phoneNumber: string
}

/** `password` omitted (or `null`) keeps the current one. */
export interface UpdateUserInput {
  fullName: string
  email: string
  phoneNumber: string
  password?: string | null
}

export interface UserFormValues {
  fullName: string
  email: string
  phoneNumber: string
  password: string
}

export type UserFormField = keyof UserFormValues

export type UserFormErrors = Partial<Record<UserFormField, string>>
