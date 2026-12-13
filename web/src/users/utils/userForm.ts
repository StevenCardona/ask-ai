import { es } from '@/i18n/es'
import { maxUserEmailChars, maxUserNameChars, maxUserPhoneChars, minPasswordLength } from '@/shared/constants/limits'
import type { UserFormErrors, UserFormField, UserFormValues } from '../models/user'

/** Same shape check as the API's email rule: something@something.something, no spaces. */
const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

/**
 * Client checks that mirror the API rules (api-reference §4.2), so most mistakes are caught before sending.
 * On edit an empty password means "keep the current one".
 */
export function validateUserForm(values: UserFormValues, mode: 'create' | 'edit'): UserFormErrors {
  const errors: UserFormErrors = {}
  const fullName = values.fullName.trim()
  const email = values.email.trim()
  const phoneNumber = values.phoneNumber.trim()

  if (fullName.length === 0 || fullName.length > maxUserNameChars) {
    errors.fullName = es.users.errors.name
  }
  if (!emailPattern.test(email) || email.length > maxUserEmailChars) {
    errors.email = es.users.errors.email
  }
  if (phoneNumber.length === 0 || phoneNumber.length > maxUserPhoneChars) {
    errors.phoneNumber = es.users.errors.phone
  }
  const passwordRequired = mode === 'create' || values.password.length > 0
  if (passwordRequired && values.password.length < minPasswordLength) {
    errors.password = es.users.errors.password(minPasswordLength)
  }
  return errors
}

/** Which form field an API error code belongs to; `undefined` → show it for the whole form. */
export function fieldForErrorCode(code: string | undefined): UserFormField | undefined {
  switch (code) {
    case 'user.invalid_name':
      return 'fullName'
    case 'user.invalid_email':
    case 'user.email_taken':
      return 'email'
    case 'user.invalid_phone':
      return 'phoneNumber'
    case 'user.invalid_password':
      return 'password'
    default:
      return undefined
  }
}
