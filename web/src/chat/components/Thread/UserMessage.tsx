import { Pencil } from 'lucide-react'
import { useState } from 'react'
import { es } from '@/i18n/es'
import { Button } from '@/shared/components/Button'
import { maxQuestionChars } from '@/shared/constants/limits'

interface UserMessageProps {
  content: string
  /** Only the last question of a saved conversation can be edited. */
  canEdit: boolean
  onEdit: (question: string) => void
}

/** The person's question (right, primary bubble), with inline edit for the last one. */
export function UserMessage({ content, canEdit, onEdit }: UserMessageProps) {
  const [isEditing, setIsEditing] = useState(false)
  const [draft, setDraft] = useState(content)

  if (isEditing) {
    const question = draft.trim()
    return (
      <li className="flex flex-col gap-2 rounded-xl border border-outline-subtle bg-surface p-3">
        <textarea
          value={draft}
          maxLength={maxQuestionChars}
          rows={3}
          autoFocus
          aria-label={es.chat.editQuestion}
          onChange={(changeEvent) => {
            setDraft(changeEvent.target.value)
          }}
          className="w-full resize-none bg-transparent text-body text-on-surface focus:outline-none"
        />
        <div className="flex justify-end gap-2">
          <Button
            variant="secondary"
            onClick={() => {
              setDraft(content)
              setIsEditing(false)
            }}
          >
            {es.common.cancel}
          </Button>
          <Button
            disabled={question.length === 0}
            onClick={() => {
              setIsEditing(false)
              onEdit(question)
            }}
          >
            {es.chat.sendEdit}
          </Button>
        </div>
      </li>
    )
  }

  return (
    <li className="group flex items-start justify-end gap-2">
      {canEdit ? (
        <button
          type="button"
          onClick={() => {
            setIsEditing(true)
          }}
          aria-label={es.chat.editQuestion}
          title={es.chat.editQuestion}
          className="mt-1.5 cursor-pointer rounded-md p-1.5 text-on-surface-muted opacity-0 transition-opacity group-hover:opacity-100 hover:text-on-surface focus-visible:opacity-100"
        >
          <Pencil size={15} aria-hidden="true" />
        </button>
      ) : null}
      <p className="max-w-[85%] rounded-xl rounded-br-sm bg-primary px-4 py-2.5 text-body wrap-anywhere whitespace-pre-wrap text-on-primary">
        {content}
      </p>
    </li>
  )
}
