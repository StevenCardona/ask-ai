import { describe, expect, it } from 'vitest'
import type { UserFormValues } from '../models/user'
import { fieldForErrorCode, validateUserForm } from '../utils/userForm'

const validValues: UserFormValues = {
  fullName: 'Ana Pérez',
  email: 'ana@empresa.com',
  phoneNumber: '300 123 4567',
  password: 'contraseña-segura',
}

describe('validateUserForm', () => {
  it('accepts valid values', () => {
    expect(validateUserForm(validValues, 'create')).toEqual({})
  })

  it('reports empty name, bad email, empty phone and short password', () => {
    const errors = validateUserForm(
      { fullName: '  ', email: 'ana@empresa', phoneNumber: '', password: 'corta' },
      'create',
    )

    expect(Object.keys(errors).sort()).toEqual(['email', 'fullName', 'password', 'phoneNumber'])
    expect(errors.password).toBe('La contraseña debe tener al menos 10 caracteres.')
  })

  it('enforces the API lengths', () => {
    const errors = validateUserForm(
      { ...validValues, fullName: 'a'.repeat(151), phoneNumber: '1'.repeat(31) },
      'create',
    )

    expect(Object.keys(errors).sort()).toEqual(['fullName', 'phoneNumber'])
  })

  it('on edit an empty password keeps the current one, but a short one is still an error', () => {
    expect(validateUserForm({ ...validValues, password: '' }, 'edit')).toEqual({})
    expect(validateUserForm({ ...validValues, password: 'corta' }, 'edit').password).toBeDefined()
    expect(validateUserForm({ ...validValues, password: '' }, 'create').password).toBeDefined()
  })
})

describe('fieldForErrorCode', () => {
  it('puts each API error under its field', () => {
    expect(fieldForErrorCode('user.invalid_name')).toBe('fullName')
    expect(fieldForErrorCode('user.email_taken')).toBe('email')
    expect(fieldForErrorCode('user.invalid_email')).toBe('email')
    expect(fieldForErrorCode('user.invalid_phone')).toBe('phoneNumber')
    expect(fieldForErrorCode('user.invalid_password')).toBe('password')
    expect(fieldForErrorCode('user.admin_protected')).toBeUndefined()
    expect(fieldForErrorCode(undefined)).toBeUndefined()
  })
})
