import { X } from 'lucide-react'
import { useId, useState, type FormEvent, type KeyboardEvent } from 'react'
import { es } from '@/i18n/es'
import { Alert } from '@/shared/components/Alert'
import { Button } from '@/shared/components/Button'
import { Dialog } from '@/shared/components/Dialog'
import { TextField } from '@/shared/components/TextField'
import { maxConversationTagChars, maxConversationTitleChars } from '@/shared/constants/limits'
import type { Conversation, UpdateConversationInput } from '../models/chat'
import { areTagsValid, normalizeTags } from '../utils/conversationTags'

interface EditConversationDialogProps {
  conversation: Conversation | null
  isSaving: boolean
  errorMessage: string | null
  onSave: (input: UpdateConversationInput) => void
  onCancel: () => void
}

/** Name + tags of a chat. The form starts again from the conversation every time it opens. */
export function EditConversationDialog({
  conversation,
  isSaving,
  errorMessage,
  onSave,
  onCancel,
}: EditConversationDialogProps) {
  return (
    <Dialog open={conversation !== null} title={es.history.editChat} onClose={onCancel}>
      {conversation ? (
        <EditConversationForm
          key={conversation.id}
          conversation={conversation}
          isSaving={isSaving}
          errorMessage={errorMessage}
          onSave={onSave}
          onCancel={onCancel}
        />
      ) : null}
    </Dialog>
  )
}

interface EditConversationFormProps extends Omit<EditConversationDialogProps, 'conversation'> {
  conversation: Conversation
}

function EditConversationForm({ conversation, isSaving, errorMessage, onSave, onCancel }: EditConversationFormProps) {
  const tagInputId = useId()
  const [title, setTitle] = useState(conversation.title)
  const [tags, setTags] = useState(conversation.tags)
  const [tagDraft, setTagDraft] = useState('')
  const [formError, setFormError] = useState<string | null>(null)

  function addTagDraft(): string[] {
    const nextTags = normalizeTags([...tags, tagDraft])
    setTags(nextTags)
    setTagDraft('')
    return nextTags
  }

  function handleTagKeyDown(keyboardEvent: KeyboardEvent<HTMLInputElement>) {
    if (keyboardEvent.key === 'Enter' || keyboardEvent.key === ',') {
      keyboardEvent.preventDefault()
      addTagDraft()
    } else if (keyboardEvent.key === 'Backspace' && tagDraft.length === 0 && tags.length > 0) {
      setTags(tags.slice(0, -1))
    }
  }

  function handleSubmit(submitEvent: FormEvent<HTMLFormElement>) {
    submitEvent.preventDefault()
    const finalTags = tagDraft.trim().length > 0 ? addTagDraft() : tags
    if (title.trim().length === 0) {
      setFormError(es.history.nameRequired)
      return
    }
    if (!areTagsValid(finalTags)) {
      setFormError(es.history.tagsHint)
      return
    }
    setFormError(null)
    onSave({ title: title.trim(), tags: finalTags })
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="mt-4 flex flex-col gap-4">
      <TextField
        label={es.history.nameLabel}
        value={title}
        maxLength={maxConversationTitleChars}
        autoFocus
        onChange={(changeEvent) => {
          setTitle(changeEvent.target.value)
        }}
      />
      <div className="flex flex-col gap-1.5">
        <label htmlFor={tagInputId} className="text-label text-on-surface-muted">
          {es.history.tagsFieldLabel}
        </label>
        <div className="flex flex-wrap items-center gap-1.5 rounded-lg border border-outline-subtle bg-background/40 p-2 focus-within:ring-2 focus-within:ring-accent">
          {tags.map((tag) => (
            <span
              key={tag}
              className="flex items-center gap-1 rounded-pill bg-primary/15 py-0.5 pr-1 pl-2.5 text-label text-primary"
            >
              {tag}
              <button
                type="button"
                onClick={() => {
                  setTags(tags.filter((existingTag) => existingTag !== tag))
                }}
                aria-label={es.history.removeTag(tag)}
                className="cursor-pointer rounded-pill p-0.5 hover:bg-primary/20"
              >
                <X size={12} aria-hidden="true" />
              </button>
            </span>
          ))}
          <input
            id={tagInputId}
            value={tagDraft}
            maxLength={maxConversationTagChars}
            placeholder={tags.length === 0 ? es.history.tagsPlaceholder : ''}
            onChange={(changeEvent) => {
              setTagDraft(changeEvent.target.value)
            }}
            onKeyDown={handleTagKeyDown}
            className="min-w-32 flex-1 bg-transparent px-1 py-1 text-caption text-on-surface placeholder:text-on-surface-muted focus:outline-none"
          />
        </div>
        <p className="text-label text-on-surface-muted">{es.history.tagsHint}</p>
      </div>
      {formError || errorMessage ? <Alert>{formError ?? errorMessage}</Alert> : null}
      <div className="flex justify-end gap-3">
        <Button variant="secondary" onClick={onCancel} disabled={isSaving}>
          {es.common.cancel}
        </Button>
        <Button type="submit" loading={isSaving}>
          {es.history.save}
        </Button>
      </div>
    </form>
  )
}
