import { afterEach, describe, expect, it, vi } from 'vitest'
import { es } from '@/i18n/es'
import { ApiError, request } from './apiClient'

function mockFetch(response: Response): ReturnType<typeof vi.fn> {
  const fetchMock = vi.fn().mockResolvedValue(response)
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function problemResponse(status: number, problem: object, headers: Record<string, string> = {}): Response {
  return new Response(JSON.stringify(problem), {
    status,
    headers: { 'Content-Type': 'application/problem+json', ...headers },
  })
}

async function captureError(promise: Promise<unknown>): Promise<ApiError> {
  try {
    await promise
  } catch (caughtError) {
    if (caughtError instanceof ApiError) {
      return caughtError
    }
    throw caughtError
  }
  throw new Error('Expected the request to fail')
}

describe('request', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('sends JSON with the session cookie and returns the parsed body', async () => {
    const fetchMock = mockFetch(Response.json({ id: '1', role: 'Admin' }))

    const user = await request<{ id: string; role: string }>('/api/auth/login', {
      method: 'POST',
      body: { email: 'admin@askai.dev', password: 'secret' },
    })

    expect(user).toEqual({ id: '1', role: 'Admin' })
    const [path, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(path).toBe('/api/auth/login')
    expect(init.credentials).toBe('include')
    expect(init.headers).toEqual({ 'Content-Type': 'application/json' })
    expect(init.body).toBe('{"email":"admin@askai.dev","password":"secret"}')
  })

  it('sends FormData as is, without a JSON content type', async () => {
    const fetchMock = mockFetch(new Response(null, { status: 204 }))
    const formData = new FormData()
    formData.append('audio', new Blob(['wav']), 'phrase.wav')

    await request('/api/audio/transcribe', { method: 'POST', body: formData })

    const [, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(init.body).toBe(formData)
    expect(init.headers).toEqual({})
  })

  it('returns undefined for 204 No Content', async () => {
    mockFetch(new Response(null, { status: 204 }))

    const result = await request('/api/auth/logout', { method: 'POST' })

    expect(result).toBeUndefined()
  })

  it('turns a ProblemDetails with code into an ApiError', async () => {
    mockFetch(
      problemResponse(401, {
        title: 'Unauthorized',
        status: 401,
        detail: 'Correo o contraseña incorrectos.',
        code: 'auth.invalid_credentials',
      }),
    )

    const apiError = await captureError(request('/api/auth/login', { method: 'POST', body: {} }))

    expect(apiError.status).toBe(401)
    expect(apiError.code).toBe('auth.invalid_credentials')
    expect(apiError.detail).toBe('Correo o contraseña incorrectos.')
  })

  it('uses the generic text when the error has no detail', async () => {
    mockFetch(problemResponse(401, { title: 'Unauthorized', status: 401 }))

    const apiError = await captureError(request('/api/auth/me'))

    expect(apiError.status).toBe(401)
    expect(apiError.code).toBeUndefined()
    expect(apiError.detail).toBe(es.errors.generic)
  })

  it('reads Retry-After on 429', async () => {
    mockFetch(
      problemResponse(
        429,
        { status: 429, detail: 'Hiciste demasiadas solicitudes seguidas.', code: 'request.rate_limited' },
        { 'Retry-After': '42' },
      ),
    )

    const apiError = await captureError(request('/api/chat', { method: 'POST', body: {} }))

    expect(apiError.code).toBe('request.rate_limited')
    expect(apiError.retryAfterSeconds).toBe(42)
  })

  it('reports a network failure with the network text', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))

    const apiError = await captureError(request('/api/documents'))

    expect(apiError.status).toBe(0)
    expect(apiError.detail).toBe(es.errors.network)
  })
})
