import { describe, expect, it } from 'vitest'
import { formatClock } from '../utils/clock'

describe('formatClock', () => {
  it('shows minutes and two-digit seconds', () => {
    expect(formatClock(0)).toBe('0:00')
    expect(formatClock(7)).toBe('0:07')
    expect(formatClock(75)).toBe('1:15')
  })
})
