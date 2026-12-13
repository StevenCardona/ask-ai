import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import type { PendingExchange } from '../models/chat'
import { appendExchange, applyChatEvent, startExchange, withoutLastExchange } from '../utils/chatStream'
import { conversationMessagesQueryKey, conversationsQueryKey } from './chatQueryKeys'
import { useAskQuestion } from './useAskQuestion'
import { useConversationMessages } from './useConversationMessages'

/**
 * Logic of one conversation: saved messages + the exchange being answered (send, stop, retry, edit the last question).
 * On `done` the exchange is written into the cache and a new chat moves to `/chat/:conversationId`.
 */
export function useChatConversation(conversationId: string | undefined) {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const messagesQuery = useConversationMessages(conversationId)
  const askQuestionMutation = useAskQuestion()
  const [pendingExchange, setPendingExchange] = useState<PendingExchange | null>(null)
  const abortControllerRef = useRef<AbortController | null>(null)

  // Leaving the conversation stops its answer (nothing is saved, like the stop button).
  useEffect(() => {
    return () => {
      abortControllerRef.current?.abort()
    }
  }, [])

  const savedMessages = messagesQuery.data ?? []
  const visibleMessages = pendingExchange?.replaceLastQuestion ? withoutLastExchange(savedMessages) : savedMessages
  const isStreaming = pendingExchange?.status === 'streaming'
  const lastMessage = savedMessages.at(-1)
  const canEditLastQuestion = pendingExchange === null && lastMessage?.role === 'Assistant'

  async function ask(question: string, replaceLastQuestion: boolean) {
    abortControllerRef.current?.abort()
    const abortController = new AbortController()
    abortControllerRef.current = abortController
    const messagesWhenSent = savedMessages
    let exchange = startExchange(question, replaceLastQuestion)
    let isDone = false
    setPendingExchange(exchange)

    try {
      await askQuestionMutation.mutateAsync({
        input: { question, conversationId: conversationId ?? null, replaceLastQuestion },
        signal: abortController.signal,
        onEvent: (chatEvent) => {
          if (chatEvent.name !== 'done') {
            exchange = applyChatEvent(exchange, chatEvent)
            setPendingExchange(exchange)
            return
          }
          isDone = true
          const answeredConversationId = chatEvent.data.conversationId
          queryClient.setQueryData(
            conversationMessagesQueryKey(answeredConversationId),
            appendExchange(messagesWhenSent, exchange, chatEvent.data.answer, chatEvent.data.durationMs),
          )
          void queryClient.invalidateQueries({ queryKey: conversationsQueryKey })
          setPendingExchange(null)
          if (answeredConversationId !== conversationId) {
            navigate(`/chat/${answeredConversationId}`, { replace: true })
          }
        },
      })
      if (!isDone && exchange.status === 'streaming') {
        setPendingExchange({ ...exchange, status: 'failed', errorMessage: es.errors.generic })
      }
    } catch (askError) {
      if (abortController.signal.aborted) {
        return
      }
      setPendingExchange({
        ...exchange,
        status: 'failed',
        errorMessage: askError instanceof ApiError ? askError.detail : es.errors.network,
      })
    }
  }

  return {
    messagesQuery,
    visibleMessages,
    pendingExchange,
    isStreaming,
    canEditLastQuestion,
    send: (question: string) => {
      void ask(question, false)
    },
    editLastQuestion: (question: string) => {
      void ask(question, true)
    },
    retry: () => {
      if (pendingExchange !== null) {
        void ask(pendingExchange.question, pendingExchange.replaceLastQuestion)
      }
    },
    stop: () => {
      abortControllerRef.current?.abort()
      setPendingExchange(null)
    },
  }
}
