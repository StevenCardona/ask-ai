import { CircleAlert, Eye, EyeOff, LogIn } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Navigate, useLocation } from 'react-router'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiClient'
import { Button } from '@/shared/ui/Button'
import { Logo } from '@/shared/ui/Logo'
import { TextField } from '@/shared/ui/TextField'
import { useCurrentUser, useLogin } from './authApi'

interface LoginLocationState {
  from?: string
}

export function LoginPage() {
  const location = useLocation()
  const currentUserQuery = useCurrentUser()
  const loginMutation = useLogin()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [isPasswordVisible, setIsPasswordVisible] = useState(false)
  const [formError, setFormError] = useState<string | null>(null)

  const requestedPath = (location.state as LoginLocationState | null)?.from ?? '/chat'

  // Also covers a successful login: the user lands in the cache and this redirect runs.
  if (currentUserQuery.data) {
    return <Navigate to={requestedPath} replace />
  }

  function handleSubmit(submitEvent: FormEvent<HTMLFormElement>) {
    submitEvent.preventDefault()
    if (email.trim().length === 0 || password.length === 0) {
      setFormError(es.login.missingFields)
      return
    }
    setFormError(null)
    loginMutation.mutate(
      { email: email.trim(), password },
      {
        onError: (loginError) => {
          setFormError(loginError instanceof ApiError ? loginError.detail : es.errors.generic)
        },
      },
    )
  }

  return (
    <div className="grid min-h-dvh lg:grid-cols-2">
      <aside className="hidden flex-col items-center justify-center gap-8 border-r border-outline-subtle bg-surface/40 p-12 lg:flex">
        <Logo variant="mark" height={240} decorative className="animate-pulse-soft" />
        <div className="max-w-md text-center">
          <p className="text-h2 text-on-background">{es.app.tagline}</p>
          <p className="mt-3 text-body text-on-surface-muted">{es.login.heroText}</p>
        </div>
      </aside>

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
                setEmail(changeEvent.target.value)
              }}
              autoFocus
            />
            <TextField
              label={es.login.passwordLabel}
              type={isPasswordVisible ? 'text' : 'password'}
              autoComplete="current-password"
              value={password}
              onChange={(changeEvent) => {
                setPassword(changeEvent.target.value)
              }}
              trailingAction={
                <button
                  type="button"
                  onClick={() => {
                    setIsPasswordVisible(!isPasswordVisible)
                  }}
                  aria-label={isPasswordVisible ? es.login.hidePassword : es.login.showPassword}
                  className="cursor-pointer rounded-md p-2 text-on-surface-muted hover:text-on-surface"
                >
                  {isPasswordVisible ? <EyeOff size={18} aria-hidden="true" /> : <Eye size={18} aria-hidden="true" />}
                </button>
              }
            />

            {formError ? (
              <div
                role="alert"
                className="flex items-start gap-2 rounded-lg border border-error/40 bg-error-container/40 p-3 text-caption text-on-surface"
              >
                <CircleAlert size={18} className="mt-0.5 shrink-0 text-error" aria-hidden="true" />
                <span>{formError}</span>
              </div>
            ) : null}

            <Button type="submit" icon={LogIn} loading={loginMutation.isPending} className="mt-2 w-full">
              {es.login.submit}
            </Button>
          </form>
        </div>
      </main>
    </div>
  )
}
