import { PanelLeft } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router'
import { DictationStatus } from '@/audio/components/DictationStatus'
import { MicButton } from '@/audio/components/MicButton'
import { useDictation } from '@/audio/hooks/useDictation'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { Alert } from '@/shared/components/Alert'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'
import { Spinner } from '@/shared/components/Spinner'
import { maxQuestionChars } from '@/shared/constants/limits'
import { Composer } from './components/Composer/Composer'
import { ConversationItem } from './components/ConversationSidebar/ConversationItem'
import { ConversationSidebar } from './components/ConversationSidebar/ConversationSidebar'
import { EditConversationDialog } from './components/EditConversationDialog'
import { EmptyChat } from './components/EmptyChat'
import { AssistantMessage } from './components/Thread/AssistantMessage'
import { Thread } from './components/Thread/Thread'
import { UserMessage } from './components/Thread/UserMessage'
import { useChatConversation } from './hooks/useChatConversation'
import { useConversationSidebar } from './hooks/useConversationSidebar'
import { stepLabel } from './utils/chatStream'

/**
 * `/chat` and `/chat/:conversationId` (smart): history sidebar (a drawer on small screens) + the conversation,
 * keyed by its id so every conversation starts from a clean state.
 */
export function ChatPage() {
  const { conversationId } = useParams()
  const sidebar = useConversationSidebar(conversationId)
  const conversations = sidebar.conversationsQuery.data ?? []

  return (
    <div className="flex h-[calc(100dvh-var(--spacing-header-h))]">
      {sidebar.isDrawerOpen ? (
        <button
          type="button"
          aria-label={es.history.closeChats}
          onClick={sidebar.closeDrawer}
          className="fixed inset-0 z-30 bg-background/70 lg:hidden"
        />
      ) : null}
      <div
        className={`${sidebar.isDrawerOpen ? 'fixed inset-y-0 left-0 z-40 flex w-72 shadow-elevated' : 'hidden'} border-r border-outline-subtle lg:static lg:z-auto lg:flex lg:w-chat-sidebar-w lg:shrink-0 lg:shadow-none`}
      >
        <ConversationSidebar
          tags={sidebar.tags}
          activeTag={sidebar.activeTag}
          canDeleteAll={conversations.length > 0}
          onSelectTag={sidebar.selectTag}
          onDeleteAll={sidebar.startDeleteAll}
          onClose={sidebar.isDrawerOpen ? sidebar.closeDrawer : undefined}
        >
          {sidebar.conversationsQuery.isPending ? (
            <div className="flex justify-center py-8">
              <Spinner />
            </div>
          ) : sidebar.conversationsQuery.isError ? (
            <Alert>
              {sidebar.conversationsQuery.error instanceof ApiError
                ? sidebar.conversationsQuery.error.detail
                : es.errors.generic}
            </Alert>
          ) : sidebar.visibleConversations.length === 0 ? (
            <p className="px-3 py-6 text-center text-caption text-on-surface-muted">
              {conversations.length === 0 ? es.history.empty : es.history.emptyFiltered}
            </p>
          ) : (
            <ul className="flex flex-col gap-0.5">
              {sidebar.visibleConversations.map((conversation) => (
                <ConversationItem
                  key={conversation.id}
                  conversation={conversation}
                  onEdit={() => {
                    sidebar.startEdit(conversation)
                  }}
                  onDelete={() => {
                    sidebar.startDelete(conversation)
                  }}
                />
              ))}
            </ul>
          )}
        </ConversationSidebar>
      </div>

      <div className="flex min-w-0 flex-1 flex-col">
        <div className="px-page-x pt-3 lg:hidden">
          <button
            type="button"
            onClick={sidebar.openDrawer}
            className="flex h-9 cursor-pointer items-center gap-2 rounded-lg px-2 text-caption text-on-surface-muted hover:bg-surface hover:text-on-surface"
          >
            <PanelLeft size={18} aria-hidden="true" />
            {es.history.openChats}
          </button>
        </div>
        <ChatConversation key={conversationId ?? 'new'} conversationId={conversationId} />
      </div>

      <EditConversationDialog
        conversation={sidebar.conversationToEdit}
        isSaving={sidebar.isSaving}
        errorMessage={sidebar.editErrorMessage}
        onSave={sidebar.saveEdit}
        onCancel={sidebar.cancelEdit}
      />
      <ConfirmDialog
        open={sidebar.conversationToDelete !== null}
        title={es.history.deleteChatTitle}
        message={sidebar.conversationToDelete ? es.history.deleteChatMessage(sidebar.conversationToDelete.title) : ''}
        confirmLabel={es.history.deleteChatConfirm}
        loading={sidebar.isDeleting}
        onConfirm={sidebar.confirmDelete}
        onCancel={sidebar.cancelDelete}
      />
      <ConfirmDialog
        open={sidebar.isDeleteAllOpen}
        title={es.history.deleteAll}
        message={es.history.deleteAllMessage}
        confirmLabel={es.history.deleteAllConfirm}
        loading={sidebar.isDeletingAll}
        onConfirm={sidebar.confirmDeleteAll}
        onCancel={sidebar.cancelDeleteAll}
      />
    </div>
  )
}

/** One conversation (smart): owns the composer text (typed or dictated) and composes the thread. */
function ChatConversation({ conversationId }: { conversationId: string | undefined }) {
  const chat = useChatConversation(conversationId)
  const [draft, setDraft] = useState('')
  // Mirror of the text box that dictation reads right away (phrases can arrive before React re-renders).
  const draftRef = useRef('')
  const dictation = useDictation({
    getCurrentText: () => {
      return draftRef.current
    },
    onText: (text) => {
      const current = draftRef.current.trimEnd()
      updateDraft((current.length > 0 ? `${current} ${text}` : text).slice(0, maxQuestionChars))
    },
  })
  const pendingExchange = chat.pendingExchange
  const lastUserIndex = chat.visibleMessages.findLastIndex((message) => message.role === 'User')
  const isDictating = dictation.status !== 'idle'

  // Ctrl+D (Cmd+D on Mac) works like the mic button; it replaces the browser's "bookmark this page" here.
  const toggleDictationRef = useRef(dictation.toggle)
  useEffect(() => {
    toggleDictationRef.current = dictation.toggle
  })
  useEffect(() => {
    const handleKeyDown = (keyboardEvent: KeyboardEvent) => {
      if ((keyboardEvent.ctrlKey || keyboardEvent.metaKey) && keyboardEvent.key.toLowerCase() === 'd') {
        keyboardEvent.preventDefault()
        toggleDictationRef.current()
      }
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => {
      window.removeEventListener('keydown', handleKeyDown)
    }
  }, [])

  function updateDraft(value: string) {
    draftRef.current = value
    setDraft(value)
  }

  function sendDraft() {
    const question = draft.trim()
    if (question.length === 0 || chat.isStreaming || isDictating) {
      return
    }
    chat.send(question)
    updateDraft('')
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
    <div className="flex min-h-0 min-w-0 flex-1 flex-col">
      {content}
      <div className="mx-auto w-full max-w-chat px-page-x pt-2 pb-6">
        <Composer
          value={draft}
          isStreaming={chat.isStreaming}
          onChange={updateDraft}
          onSend={sendDraft}
          onStop={chat.stop}
          placeholder={dictation.status === 'listening' ? es.dictation.placeholder : undefined}
          sendBlockedReason={isDictating ? es.dictation.sendBlocked : null}
          micButton={<MicButton status={dictation.status} onToggle={dictation.toggle} />}
          activity={
            <DictationStatus
              status={dictation.status}
              isSpeaking={dictation.isSpeaking}
              level={dictation.level}
              elapsedSeconds={dictation.elapsedSeconds}
              pendingPhrases={dictation.pendingPhrases}
            />
          }
        />
      </div>
    </div>
  )
}
