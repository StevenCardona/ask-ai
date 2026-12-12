import { useEffect, useRef } from 'react'
import { es } from '@/i18n/es'
import { Button } from './Button'

interface ConfirmDialogProps {
  open: boolean
  title: string
  message: string
  confirmLabel: string
  loading?: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** Native modal `<dialog>` (focus trap and Esc for free) for destructive confirmations. */
export function ConfirmDialog({
  open,
  title,
  message,
  confirmLabel,
  loading = false,
  onConfirm,
  onCancel,
}: ConfirmDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = dialogRef.current
    if (dialog === null) {
      return
    }
    if (open && !dialog.open) {
      dialog.showModal()
    } else if (!open && dialog.open) {
      dialog.close()
    }
  }, [open])

  return (
    <dialog
      ref={dialogRef}
      onCancel={(cancelEvent) => {
        cancelEvent.preventDefault()
        onCancel()
      }}
      className="m-auto w-full max-w-md rounded-xl border border-outline-subtle bg-surface p-6 text-on-surface shadow-elevated"
    >
      <h2 className="text-h3">{title}</h2>
      <p className="mt-2 text-caption text-on-surface-muted">{message}</p>
      <div className="mt-6 flex justify-end gap-3">
        <Button variant="secondary" onClick={onCancel} disabled={loading}>
          {es.common.cancel}
        </Button>
        <Button variant="destructive" onClick={onConfirm} loading={loading}>
          {confirmLabel}
        </Button>
      </div>
    </dialog>
  )
}
