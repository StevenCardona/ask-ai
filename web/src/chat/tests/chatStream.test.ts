import { describe, expect, it } from 'vitest'
import type { ChatMessage } from '../models/chat'
import { appendExchange, applyChatEvent, startExchange, stepLabel, withoutLastExchange } from '../utils/chatStream'

const savedMessages: ChatMessage[] = [
  {
    id: '1',
    role: 'User',
    content: '¿Cuántos días de vacaciones tengo?',
    durationMs: null,
    createdAt: '2026-12-11T10:00:00Z',
  },
  {
    id: '2',
    role: 'Assistant',
    content: 'Tienes 15 días hábiles.',
    durationMs: 900,
    createdAt: '2026-12-11T10:00:01Z',
  },
]

describe('applyChatEvent', () => {
  it('follows the steps and appends the streamed text', () => {
    let exchange = startExchange('¿Y se acumulan?', false)
    exchange = applyChatEvent(exchange, { name: 'status', data: { step: 'rewriting' } })
    exchange = applyChatEvent(exchange, { name: 'status', data: { step: 'found', passages: 2 } })
    exchange = applyChatEvent(exchange, { name: 'delta', data: { text: 'Sí, hasta ' } })
    exchange = applyChatEvent(exchange, { name: 'delta', data: { text: 'dos períodos.' } })

    expect(exchange.step).toBe('found')
    expect(exchange.passages).toBe(2)
    expect(exchange.streamedText).toBe('Sí, hasta dos períodos.')
    expect(exchange.status).toBe('streaming')
  })

  it('marks the exchange as failed with the backend message', () => {
    const exchange = applyChatEvent(startExchange('Hola', false), {
      name: 'error',
      data: { code: 'chat.busy', message: 'El asistente está ocupado en este momento.' },
    })

    expect(exchange.status).toBe('failed')
    expect(exchange.errorMessage).toBe('El asistente está ocupado en este momento.')
  })
})

describe('stepLabel', () => {
  it('uses the KB texts, with the number of passages', () => {
    expect(stepLabel('received')).toBe('Enviando consulta…')
    expect(stepLabel('found', 1)).toBe('Encontré 1 fragmento relevante')
    expect(stepLabel('found', 3)).toBe('Encontré 3 fragmentos relevantes')
  })
})

describe('thread helpers', () => {
  it('hides the last question and answer', () => {
    expect(withoutLastExchange(savedMessages)).toEqual([])
  })

  it('appends a new exchange, or replaces the last one when the question was edited', () => {
    const appended = appendExchange(savedMessages, startExchange('¿Y se acumulan?', false), 'Sí.', 500)
    const replaced = appendExchange(savedMessages, startExchange('¿Cuántos días son?', true), '15 días.', 700)

    expect(appended.map((message) => message.content)).toEqual([
      '¿Cuántos días de vacaciones tengo?',
      'Tienes 15 días hábiles.',
      '¿Y se acumulan?',
      'Sí.',
    ])
    expect(replaced.map((message) => message.content)).toEqual(['¿Cuántos días son?', '15 días.'])
    expect(replaced[1].durationMs).toBe(700)
  })
})
