import { CircleAlert, CircleCheck, X } from 'lucide-react'
import { useCallback, useState, type ReactNode } from 'react'
import { es } from '@/i18n/es'
import { ToastContext, type ToastInput } from '@/shared/hooks/useToast'

interface ToastItem extends ToastInput {
  id: number
}

const autoDismissMilliseconds = 4000
let nextToastId = 1

/** Shows toasts at the bottom right; each one closes by itself after a few seconds. */
export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([])

  const dismissToast = useCallback((toastId: number) => {
    setToasts((currentToasts) => currentToasts.filter((toast) => toast.id !== toastId))
  }, [])

  const showToast = useCallback(
    (toast: ToastInput) => {
      const toastId = nextToastId++
      setToasts((currentToasts) => [...currentToasts, { ...toast, id: toastId }])
      window.setTimeout(() => {
        dismissToast(toastId)
      }, autoDismissMilliseconds)
    },
    [dismissToast],
  )

  return (
    <ToastContext.Provider value={showToast}>
      {children}
      <div
        className="fixed inset-x-4 top-[calc(var(--spacing-header-h)+12px)] z-50 flex flex-col gap-3 sm:inset-x-auto sm:right-6 sm:w-96 pointer-events-none"
        aria-live="polite"
      >
        {toasts.map((toast) => (
          <div
            key={toast.id}
            role={toast.tone === 'error' ? 'alert' : 'status'}
            className={`pointer-events-auto flex animate-toast-in items-center gap-3 rounded-lg border bg-surface p-4 shadow-elevated ${toast.tone === 'success' ? 'border-success/40' : 'border-error/40'}`}
          >
            {toast.tone === 'success' ? (
              <CircleCheck size={24} className="shrink-0 text-success" aria-hidden="true" />
            ) : (
              <CircleAlert size={24} className="shrink-0 text-error" aria-hidden="true" />
            )}
            <p className="flex-1 text-caption text-on-surface">{toast.message}</p>
            <button
              type="button"
              onClick={() => {
                dismissToast(toast.id)
              }}
              className="cursor-pointer rounded-sm p-1 text-on-surface-muted hover:text-on-surface"
              aria-label={es.common.close}
            >
              <X size={16} aria-hidden="true" />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}
