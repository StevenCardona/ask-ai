import { useState } from 'react'
import { useNavigate } from 'react-router'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { useToast } from '@/shared/hooks/useToast'
import type { Conversation, UpdateConversationInput } from '../models/chat'
import { allTags, filterByTag } from '../utils/conversationTags'
import { useConversations } from './useConversations'
import { useDeleteAllConversations } from './useDeleteAllConversations'
import { useDeleteConversation } from './useDeleteConversation'
import { useUpdateConversation } from './useUpdateConversation'

/**
 * Logic of the history sidebar: list + tag filter, drawer on small screens, edit dialog and delete confirmations.
 * Deleting the open chat (or all of them) goes to a new chat.
 */
export function useConversationSidebar(activeConversationId: string | undefined) {
  const navigate = useNavigate()
  const showToast = useToast()
  const conversationsQuery = useConversations()
  const updateMutation = useUpdateConversation()
  const deleteMutation = useDeleteConversation()
  const deleteAllMutation = useDeleteAllConversations()
  const [selectedTag, setSelectedTag] = useState<string | null>(null)
  // The drawer belongs to the chat it was opened from: opening another chat (or a new one) closes it.
  const [drawerOpenedFor, setDrawerOpenedFor] = useState<string | null>(null)
  const drawerOwner = activeConversationId ?? 'new'
  const isDrawerOpen = drawerOpenedFor === drawerOwner
  const [conversationToEdit, setConversationToEdit] = useState<Conversation | null>(null)
  const [editErrorMessage, setEditErrorMessage] = useState<string | null>(null)
  const [conversationToDelete, setConversationToDelete] = useState<Conversation | null>(null)
  const [isDeleteAllOpen, setIsDeleteAllOpen] = useState(false)

  const conversations = conversationsQuery.data ?? []
  const tags = allTags(conversations)
  // A tag that no conversation uses any more (renamed or deleted) stops filtering.
  const activeTag = tags.find((tag) => tag.toLowerCase() === selectedTag?.toLowerCase()) ?? null

  function showError(error: unknown) {
    showToast({ tone: 'error', message: error instanceof ApiError ? error.detail : es.errors.generic })
  }

  return {
    conversationsQuery,
    visibleConversations: filterByTag(conversations, activeTag),
    tags,
    activeTag,
    selectTag: setSelectedTag,
    isDrawerOpen,
    openDrawer: () => {
      setDrawerOpenedFor(drawerOwner)
    },
    closeDrawer: () => {
      setDrawerOpenedFor(null)
    },

    conversationToEdit,
    editErrorMessage,
    isSaving: updateMutation.isPending,
    startEdit: (conversation: Conversation) => {
      setEditErrorMessage(null)
      setConversationToEdit(conversation)
    },
    cancelEdit: () => {
      setConversationToEdit(null)
    },
    saveEdit: (input: UpdateConversationInput) => {
      if (conversationToEdit === null) {
        return
      }
      updateMutation.mutate(
        { conversationId: conversationToEdit.id, input },
        {
          onSuccess: () => {
            setConversationToEdit(null)
            showToast({ tone: 'success', message: es.history.chatUpdated })
          },
          onError: (updateError) => {
            setEditErrorMessage(updateError instanceof ApiError ? updateError.detail : es.errors.generic)
          },
        },
      )
    },

    conversationToDelete,
    isDeleting: deleteMutation.isPending,
    startDelete: setConversationToDelete,
    cancelDelete: () => {
      setConversationToDelete(null)
    },
    confirmDelete: () => {
      if (conversationToDelete === null) {
        return
      }
      const deletedConversationId = conversationToDelete.id
      deleteMutation.mutate(deletedConversationId, {
        onSuccess: () => {
          showToast({ tone: 'success', message: es.history.chatDeleted })
          if (deletedConversationId === activeConversationId) {
            navigate('/chat', { replace: true })
          }
        },
        onError: showError,
        onSettled: () => {
          setConversationToDelete(null)
        },
      })
    },

    isDeleteAllOpen,
    isDeletingAll: deleteAllMutation.isPending,
    startDeleteAll: () => {
      setIsDeleteAllOpen(true)
    },
    cancelDeleteAll: () => {
      setIsDeleteAllOpen(false)
    },
    confirmDeleteAll: () => {
      deleteAllMutation.mutate(undefined, {
        onSuccess: () => {
          showToast({ tone: 'success', message: es.history.allChatsDeleted })
          setSelectedTag(null)
          navigate('/chat', { replace: true })
        },
        onError: showError,
        onSettled: () => {
          setIsDeleteAllOpen(false)
        },
      })
    },
  }
}
