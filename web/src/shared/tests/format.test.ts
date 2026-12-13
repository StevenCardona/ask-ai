import { describe, expect, it } from 'vitest'
import { formatDate, formatDuration, formatFileSize } from '@/shared/utils/format'

describe('formatFileSize', () => {
  it('shows kilobytes under 1 MB', () => {
    expect(formatFileSize(2184)).toBe('2 KB')
  })

  it('never shows 0 KB', () => {
    expect(formatFileSize(10)).toBe('1 KB')
  })

  it('shows megabytes with one decimal and a comma', () => {
    expect(formatFileSize(2.4 * 1024 * 1024)).toBe('2,4 MB')
  })
})

describe('formatDate', () => {
  it('shows day, short month and year in Spanish', () => {
    expect(formatDate('2026-12-11T15:00:00Z')).toMatch(/^11 dic 2026$/)
  })
})

describe('formatDuration', () => {
  it('shows seconds with one decimal and a comma', () => {
    expect(formatDuration(1834)).toBe('1,8')
    expect(formatDuration(947)).toBe('0,9')
  })
})
