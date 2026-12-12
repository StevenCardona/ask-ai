import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { Alert } from '@/shared/components/Alert'
import { Spinner } from '@/shared/components/Spinner'
import { Composer } from './components/Composer/Composer'
import { EmptyChat } from './components/EmptyChat'
import { AssistantMessage } from './components/Thread/AssistantMessage'
import { Thread } from './components/Thread/Thread'
import { UserMessage } from './components/Thread/UserMessage'
import { useChatConversation } from './hooks/useChatConversation'
import { stepLabel } from './utils/chatStream'

/** `/chat` and `/chat/:conversationId`. Keyed by the id, so every conversation starts from a clean state. */
export function ChatPage() {
  const { conversationId } = useParams()
  return <ChatConversation key={conversationId ?? 'new'} conversationId={conversationId} />
}

/** One conversation (smart): owns the composer text and composes the thread. */
function ChatConversation({ conversationId }: { conversationId: string | undefined }) {
  const chat = useChatConversation(conversationId)
  const [draft, setDraft] = useState('')
  const pendingExchange = chat.pendingExchange
  const lastUserIndex = chat.visibleMessages.findLastIndex((message) => message.role === 'User')

  function sendDraft() {
    const question = draft.trim()
    if (question.length === 0 || chat.isStreaming) {
      return
    }
    chat.send(question)
    setDraft('')
  }

  let content
  if (conversationId !== undefined && chat.messagesQuery.isPending) {
    content = (
      <div className="flex flex-1 items-center justify-center">
        <Spinner size={28} />
      </div>
    )
  } else if (chat.messagesQuery.isError) {
    content = (
      <div className="mx-auto flex w-full max-w-chat flex-1 flex-col items-start gap-4 px-page-x py-10">
        <Alert>
          {chat.messagesQuery.error instanceof ApiError ? chat.messagesQuery.error.detail : es.chat.loadError}
        </Alert>
        <Link to="/chat" className="text-caption text-accent hover:underline">
          {es.chat.startNewChat}
        </Link>
      </div>
    )
  } else if (chat.visibleMessages.length === 0 && pendingExchange === null) {
    content = <EmptyChat />
  } else {
    content = (
      <Thread
        scrollKey={`${chat.visibleMessages.length}-${pendingExchange?.step ?? ''}-${pendingExchange?.streamedText.length ?? 0}-${pendingExchange?.status ?? ''}`}
      >
        {chat.visibleMessages.map((message, messageIndex) =>
          message.role === 'User' ? (
            <UserMessage
              key={message.id}
              content={message.content}
              canEdit={chat.canEditLastQuestion && messageIndex === lastUserIndex}
              onEdit={chat.editLastQuestion}
            />
          ) : (
            <AssistantMessage
              key={message.id}
              state="answered"
              content={message.content}
              durationMs={message.durationMs}
            />
          ),
        )}
        {pendingExchange === null ? null : (
          <>
            <UserMessage content={pendingExchange.question} canEdit={false} onEdit={chat.editLastQuestion} />
            {pendingExchange.status === 'failed' ? (
              <AssistantMessage
                state="failed"
                errorMessage={pendingExchange.errorMessage ?? es.errors.generic}
                onRetry={chat.retry}
              />
            ) : pendingExchange.streamedText.length === 0 ? (
              <AssistantMessage state="thinking" stepText={stepLabel(pendingExchange.step, pendingExchange.passages)} />
            ) : (
              <AssistantMessage
                state="streaming"
                content={pendingExchange.streamedText}
                stepText={stepLabel(pendingExchange.step, pendingExchange.passages)}
              />
            )}
          </>
        )}
      </Thread>
    )
  }

  return (
    <div className="flex h-[calc(100dvh-var(--spacing-header-h))] flex-col">
      {content}
      <div className="mx-auto w-full max-w-chat px-page-x pt-2 pb-6">
        <Composer
          value={draft}
          isStreaming={chat.isStreaming}
          onChange={setDraft}
          onSend={sendDraft}
          onStop={chat.stop}
        />
      </div>
    </div>
  )
}
