import { describe, expect, it } from 'vitest'
import type { Conversation } from '../models/chat'
import { allTags, areTagsValid, filterByTag, normalizeTags } from '../utils/conversationTags'

function conversation(title: string, tags: string[]): Conversation {
  return { id: title, title, tags, createdAt: '2026-12-11T10:00:00Z', updatedAt: '2026-12-11T10:00:00Z' }
}

describe('normalizeTags', () => {
  it('trims, drops blanks and repeats ignoring case like the API', () => {
    expect(normalizeTags(['rrhh', 'Vacaciones', ' rrhh ', '', '  ', 'VACACIONES'])).toEqual(['rrhh', 'Vacaciones'])
  })
})

describe('areTagsValid', () => {
  it('accepts up to 10 tags of up to 30 characters', () => {
    expect(areTagsValid(Array.from({ length: 10 }, (_value, index) => `tag${index}`))).toBe(true)
    expect(areTagsValid(Array.from({ length: 11 }, (_value, index) => `tag${index}`))).toBe(false)
    expect(areTagsValid(['x'.repeat(31)])).toBe(false)
  })
})

describe('tag filter', () => {
  const conversations = [
    conversation('Vacaciones', ['rrhh', 'Vacaciones']),
    conversation('Horario', ['RRHH']),
    conversation('Sin etiquetas', []),
  ]

  it('lists every tag once, sorted', () => {
    expect(allTags(conversations)).toEqual(['rrhh', 'Vacaciones'])
  })

  it('filters by tag ignoring case, or returns all without a tag', () => {
    expect(filterByTag(conversations, 'rrhh').map((item) => item.title)).toEqual(['Vacaciones', 'Horario'])
    expect(filterByTag(conversations, null)).toHaveLength(3)
  })
})
