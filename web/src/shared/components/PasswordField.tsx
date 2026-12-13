import { Eye, EyeOff } from 'lucide-react'
import { useState, type ComponentProps } from 'react'
import { es } from '@/i18n/es'
import { TextField } from './TextField'

type PasswordFieldProps = Omit<ComponentProps<typeof TextField>, 'type' | 'trailingAction'>

/** `TextField` for passwords with a show/hide button (only local UI state). */
export function PasswordField(textFieldProps: PasswordFieldProps) {
  const [isVisible, setIsVisible] = useState(false)

  return (
    <TextField
      {...textFieldProps}
      type={isVisible ? 'text' : 'password'}
      trailingAction={
        <button
          type="button"
          onClick={() => {
            setIsVisible(!isVisible)
          }}
          aria-label={isVisible ? es.common.hidePassword : es.common.showPassword}
          className="cursor-pointer rounded-md p-2 text-on-surface-muted hover:text-on-surface"
        >
          {isVisible ? <EyeOff size={18} aria-hidden="true" /> : <Eye size={18} aria-hidden="true" />}
        </button>
      }
    />
  )
}
