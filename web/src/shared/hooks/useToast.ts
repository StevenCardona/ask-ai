import { createContext, useContext } from 'react'

export type ToastTone = 'success' | 'error'

export interface ToastInput {
  tone: ToastTone
  message: string
}

export type ShowToast = (toast: ToastInput) => void

export const ToastContext = createContext<ShowToast | null>(null)

/** Returns `showToast({ tone, message })`. Needs `ToastProvider` above. */
export function useToast(): ShowToast {
  const showToast = useContext(ToastContext)
  if (showToast === null) {
    throw new Error('useToast must be used inside ToastProvider')
  }
  return showToast
}
