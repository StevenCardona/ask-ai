/** A saved message (`GET /api/conversations/{id}/messages`). */
export interface ChatMessage {
  id: string
  role: 'User' | 'Assistant'
  content: string
  /** Answers only. */
  durationMs: number | null
  createdAt: string
}

/** One of the caller's conversations (`GET /api/conversations`). */
export interface Conversation {
  id: string
  title: string
  tags: string[]
  createdAt: string
  /** Last activity. */
  updatedAt: string
}

/** Body of `PATCH /api/conversations/{id}`: the name and the full tag list. */
export interface UpdateConversationInput {
  title: string
  tags: string[]
}

/** Body of `POST /api/chat` (api-reference §4.4). */
export interface AskQuestionInput {
  question: string
  conversationId: string | null
  replaceLastQuestion: boolean
}

/** `received` is shown by the app itself right after sending; the rest come from `status` events. */
export type ChatStep = 'received' | 'rewriting' | 'searching' | 'found' | 'generating'

/** Chat stream events (api-reference §6.2). */
export type ChatEvent =
  | { name: 'status'; data: { step: Exclude<ChatStep, 'received'>; passages?: number } }
  | { name: 'delta'; data: { text: string } }
  | { name: 'done'; data: { conversationId: string; answer: string; durationMs: number } }
  | { name: 'error'; data: { code: string; message: string } }

/** The question being answered right now. Never saved in the cache: stop and errors save nothing. */
export interface PendingExchange {
  question: string
  replaceLastQuestion: boolean
  status: 'streaming' | 'failed'
  step: ChatStep
  passages?: number
  streamedText: string
  errorMessage?: string
}
