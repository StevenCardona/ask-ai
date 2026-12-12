import { useEffect, useRef, type ReactNode } from 'react'

interface DialogProps {
  open: boolean
  title: string
  /** Esc and the close request of the browser. */
  onClose: () => void
  /** Body and buttons, composed by the caller. */
  children: ReactNode
}

/** Native modal `<dialog>` shell (focus trap and Esc for free). `ConfirmDialog` and form dialogs compose it. */
export function Dialog({ open, title, onClose, children }: DialogProps) {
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
      aria-label={title}
      onCancel={(cancelEvent) => {
        cancelEvent.preventDefault()
        onClose()
      }}
      className="m-auto w-full max-w-md rounded-xl border border-outline-subtle bg-surface p-6 text-on-surface shadow-elevated"
    >
      <h2 className="text-h3">{title}</h2>
      {open ? children : null}
    </dialog>
  )
}
