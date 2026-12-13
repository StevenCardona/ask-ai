import { useState } from 'react'
import { Navigate, useLocation } from 'react-router'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { LoginForm } from './components/LoginForm'
import { LoginHero } from './components/LoginHero'
import { useCurrentUser } from './hooks/useCurrentUser'
import { useLogin } from './hooks/useLogin'

interface LoginLocationState {
  from?: string
}

/** `/login` (smart): form state, blank-field check and login; after it, back to the route the person asked for. */
export function LoginPage() {
  const location = useLocation()
  const currentUserQuery = useCurrentUser()
  const loginMutation = useLogin()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  const requestedPath = (location.state as LoginLocationState | null)?.from ?? '/chat'

  // Also covers a successful login: the user lands in the cache and this redirect runs.
  if (currentUserQuery.data) {
    return <Navigate to={requestedPath} replace />
  }

  function submitLogin() {
    if (email.trim().length === 0 || password.length === 0) {
      setErrorMessage(es.login.missingFields)
      return
    }
    setErrorMessage(null)
    loginMutation.mutate(
      { email: email.trim(), password },
      {
        onError: (loginError) => {
          setErrorMessage(loginError instanceof ApiError ? loginError.detail : es.errors.generic)
        },
      },
    )
  }

  return (
    <div className="grid min-h-dvh lg:grid-cols-2">
      <LoginHero />
      <LoginForm
        email={email}
        password={password}
        errorMessage={errorMessage}
        isSubmitting={loginMutation.isPending}
        onEmailChange={setEmail}
        onPasswordChange={setPassword}
        onSubmit={submitLogin}
      />
    </div>
  )
}
