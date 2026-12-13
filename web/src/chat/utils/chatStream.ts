import { es } from '@/i18n/es'
import type { ChatEvent, ChatMessage, ChatStep, PendingExchange } from '../models/chat'

export function startExchange(question: string, replaceLastQuestion: boolean): PendingExchange {
  return { question, replaceLastQuestion, status: 'streaming', step: 'received', streamedText: '' }
}

/** Applies one stream event to the pending exchange. `done` is handled by the caller (it saves the exchange). */
export function applyChatEvent(exchange: PendingExchange, chatEvent: ChatEvent): PendingExchange {
  if (chatEvent.name === 'status') {
    return { ...exchange, step: chatEvent.data.step, passages: chatEvent.data.passages }
  }
  if (chatEvent.name === 'delta') {
    return { ...exchange, streamedText: exchange.streamedText + chatEvent.data.text }
  }
  if (chatEvent.name === 'error') {
    return { ...exchange, status: 'failed', errorMessage: chatEvent.data.message }
  }
  return exchange
}

/** KB §5 label of a progress step. */
export function stepLabel(step: ChatStep, passages?: number): string {
  if (step === 'found') {
    return es.chat.steps.found(passages ?? 0)
  }
  return es.chat.steps[step]
}

/** The thread without its last question and answer (hidden while an edited question is being answered). */
export function withoutLastExchange(messages: ChatMessage[]): ChatMessage[] {
  return messages.slice(0, Math.max(0, messages.length - 2))
}

/** The saved messages after a finished exchange, as the API now stores them (ids are temporary until the refetch). */
export function appendExchange(
  messages: ChatMessage[],
  exchange: PendingExchange,
  answer: string,
  durationMs: number,
): ChatMessage[] {
  const createdAt = new Date().toISOString()
  const baseMessages = exchange.replaceLastQuestion ? withoutLastExchange(messages) : messages
  return [
    ...baseMessages,
    { id: `local-question-${createdAt}`, role: 'User', content: exchange.question, durationMs: null, createdAt },
    { id: `local-answer-${createdAt}`, role: 'Assistant', content: answer, durationMs, createdAt },
  ]
}
