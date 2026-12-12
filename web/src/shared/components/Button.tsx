import type { LucideIcon } from 'lucide-react'
import type { ButtonHTMLAttributes } from 'react'
import { Spinner } from './Spinner'

type ButtonVariant = 'primary' | 'secondary' | 'destructive' | 'icon'

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant
  icon?: LucideIcon
  loading?: boolean
}

const variantClasses: Record<ButtonVariant, string> = {
  primary: 'bg-primary text-on-primary hover:bg-primary/90 px-5 h-11',
  secondary: 'border border-outline text-on-surface hover:bg-surface px-5 h-11',
  destructive: 'bg-error text-on-primary hover:bg-error/90 px-5 h-11',
  icon: 'size-11 bg-surface text-on-surface hover:bg-surface-elevated',
}

/** Board buttons: primary (Enviar), secondary (Cancelar), destructive (Eliminar) and icon (send, mic, menu). */
export function Button({
  variant = 'primary',
  icon: Icon,
  loading = false,
  disabled,
  type = 'button',
  className = '',
  children,
  ...buttonProps
}: ButtonProps) {
  return (
    <button
      type={type}
      disabled={disabled || loading}
      className={`inline-flex shrink-0 cursor-pointer items-center justify-center gap-2 rounded-lg text-caption font-medium transition-colors disabled:cursor-not-allowed disabled:opacity-50 ${variantClasses[variant]} ${className}`}
      {...buttonProps}
    >
      {loading ? <Spinner size={18} /> : Icon ? <Icon size={18} aria-hidden="true" /> : null}
      {children}
    </button>
  )
}
