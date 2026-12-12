import { useMutation } from '@tanstack/react-query'
import { readServerSentEvents } from '@/shared/api/readServerSentEvents'
import { chatApi } from '../apis/chatApi'
import type { AskQuestionInput, ChatEvent } from '../models/chat'

interface AskQuestionVariables {
  input: AskQuestionInput
  signal: AbortSignal
  onEvent: (chatEvent: ChatEvent) => void
}

/** Sends a question and reports every stream event. A mutation, so a `401` ends the session like any other call. */
export function useAskQuestion() {
  return useMutation({
    mutationFn: async ({ input, signal, onEvent }: AskQuestionVariables) => {
      const eventStream = await chatApi.askQuestion(input, signal)
      await readServerSentEvents(eventStream, (serverSentEvent) => {
        onEvent(serverSentEvent as ChatEvent)
      })
    },
  })
}
