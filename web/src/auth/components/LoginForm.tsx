import { LogIn } from 'lucide-react'
import type { FormEvent } from 'react'
import { es } from '@/i18n/es'
import { Alert } from '@/shared/components/Alert'
import { Button } from '@/shared/components/Button'
import { Logo } from '@/shared/components/Logo'
import { PasswordField } from '@/shared/components/PasswordField'
import { TextField } from '@/shared/components/TextField'

interface LoginFormProps {
  email: string
  password: string
  errorMessage: string | null
  isSubmitting: boolean
  onEmailChange: (email: string) => void
  onPasswordChange: (password: string) => void
  onSubmit: () => void
}

/** Right half of the login: logo, fields, error box and submit. */
export function LoginForm({
  email,
  password,
  errorMessage,
  isSubmitting,
  onEmailChange,
  onPasswordChange,
  onSubmit,
}: LoginFormProps) {
  function handleSubmit(submitEvent: FormEvent<HTMLFormElement>) {
    submitEvent.preventDefault()
    onSubmit()
  }

  return (
    <main className="flex items-center justify-center px-page-x py-12">
      <div className="w-full max-w-sm">
        <Logo height={48} />
        <h1 className="mt-10 text-h2 text-on-background">{es.login.title}</h1>
        <p className="mt-1 text-caption text-on-surface-muted">{es.login.subtitle}</p>

        <form onSubmit={handleSubmit} noValidate className="mt-8 flex flex-col gap-5">
          <TextField
            label={es.login.emailLabel}
            type="email"
            autoComplete="email"
            placeholder={es.login.emailPlaceholder}
            value={email}
            onChange={(changeEvent) => {
              onEmailChange(changeEvent.target.value)
            }}
            autoFocus
          />
          <PasswordField
            label={es.login.passwordLabel}
            autoComplete="current-password"
            value={password}
            onChange={(changeEvent) => {
              onPasswordChange(changeEvent.target.value)
            }}
          />
          {errorMessage ? <Alert>{errorMessage}</Alert> : null}
          <Button type="submit" icon={LogIn} loading={isSubmitting} className="mt-2 w-full">
            {es.login.submit}
          </Button>
        </form>
      </div>
    </main>
  )
}
