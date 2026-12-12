import { QueryClient } from '@tanstack/react-query'
import { describe, expect, it } from 'vitest'
import { ApiError } from '@/shared/api/apiError'
import { currentUserQueryKey } from '../hooks/authQueryKeys'
import type { SessionUser } from '../models/session'
import { clearSessionOnUnauthorized } from '../utils/session'

const adminUser: SessionUser = { id: '1', fullName: 'Admin Demo', email: 'admin@askai.dev', role: 'Admin' }

function createLoggedInClient(): QueryClient {
  const queryClient = new QueryClient()
  queryClient.setQueryData(currentUserQueryKey, adminUser)
  queryClient.setQueryData(['documents'], [{ id: 'document-1' }])
  return queryClient
}

describe('clearSessionOnUnauthorized', () => {
  it('ends the session and drops cached data on 401', () => {
    const queryClient = createLoggedInClient()

    clearSessionOnUnauthorized(queryClient, new ApiError(401, 'Sesión no válida'))

    expect(queryClient.getQueryData(currentUserQueryKey)).toBeNull()
    expect(queryClient.getQueryData(['documents'])).toBeUndefined()
  })

  it('keeps the session on other errors', () => {
    const queryClient = createLoggedInClient()

    clearSessionOnUnauthorized(queryClient, new ApiError(404, 'No encontramos el documento.'))
    clearSessionOnUnauthorized(queryClient, new Error('boom'))

    expect(queryClient.getQueryData(currentUserQueryKey)).toEqual(adminUser)
    expect(queryClient.getQueryData(['documents'])).toEqual([{ id: 'document-1' }])
  })
})
