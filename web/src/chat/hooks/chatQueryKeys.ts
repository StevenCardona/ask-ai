/** Every conversation query starts with this key, so one invalidation refreshes the list and the messages. */
export const conversationsQueryKey = ['conversations'] as const

export const conversationListQueryKey = [...conversationsQueryKey, 'list'] as const

export function conversationMessagesQueryKey(conversationId: string) {
  return [...conversationsQueryKey, conversationId, 'messages'] as const
}
