import { describe, expect, it } from 'vitest'
import { getInitials } from '@/shared/utils/initials'

describe('getInitials', () => {
  it('uses the first letter of the first and last words', () => {
    expect(getInitials('Ana María Pérez')).toBe('AP')
  })

  it('uses one letter for a single word', () => {
    expect(getInitials('admin')).toBe('A')
  })

  it('ignores extra spaces', () => {
    expect(getInitials('  steven   cardona ')).toBe('SC')
  })

  it('falls back to a question mark for an empty name', () => {
    expect(getInitials('   ')).toBe('?')
  })
})
