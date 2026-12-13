import { maxConversationTagChars, maxConversationTags } from '@/shared/constants/limits'
import type { Conversation } from '../models/chat'

/** Same rules as the API: trimmed, no blanks, no repeats ignoring case (first spelling wins). */
export function normalizeTags(tags: string[]): string[] {
  const normalizedTags: string[] = []
  for (const tag of tags) {
    const trimmedTag = tag.trim()
    const isRepeated = normalizedTags.some((existingTag) => existingTag.toLowerCase() === trimmedTag.toLowerCase())
    if (trimmedTag.length > 0 && !isRepeated) {
      normalizedTags.push(trimmedTag)
    }
  }
  return normalizedTags
}

/** True when the API would accept the tags (≤ 10 tags of ≤ 30 characters). */
export function areTagsValid(tags: string[]): boolean {
  return tags.length <= maxConversationTags && tags.every((tag) => tag.length <= maxConversationTagChars)
}

/** Every tag used by the conversations, once (first spelling wins), sorted for the filter. */
export function allTags(conversations: Conversation[]): string[] {
  return normalizeTags(conversations.flatMap((conversation) => conversation.tags)).sort((firstTag, secondTag) =>
    firstTag.localeCompare(secondTag, 'es', { sensitivity: 'base' }),
  )
}

/** Conversations with the tag, ignoring case (like `GET /api/conversations?tag=`); all of them without a tag. */
export function filterByTag(conversations: Conversation[], tag: string | null): Conversation[] {
  if (tag === null) {
    return conversations
  }
  return conversations.filter((conversation) =>
    conversation.tags.some((conversationTag) => conversationTag.toLowerCase() === tag.toLowerCase()),
  )
}
