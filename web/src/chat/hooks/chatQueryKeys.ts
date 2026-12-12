/** Every conversation query starts with this key (the history list arrives in FE-05). */
export const conversationsQueryKey = ['conversations'] as const

export function conversationMessagesQueryKey(conversationId: string) {
  return [...conversationsQueryKey, conversationId, 'messages'] as const
}
