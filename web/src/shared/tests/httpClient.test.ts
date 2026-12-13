import { AxiosError, AxiosHeaders, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios'
import { describe, expect, it } from 'vitest'
import { es } from '@/i18n/es'
import { ApiError } from '@/shared/api/apiError'
import { httpClient, type ByteStream } from '@/shared/api/httpClient'

interface FakeResponse {
  status: number
  body?: unknown
  headers?: Record<string, string>
}

/** Answers like the server would and records the request axios built. */
function fakeServer(fakeResponse: FakeResponse) {
  const requests: InternalAxiosRequestConfig[] = []
  const adapter: AxiosAdapter = async (config) => {
    requests.push(config)
    const response = {
      data: fakeResponse.body,
      status: fakeResponse.status,
      statusText: '',
      headers: new AxiosHeaders(fakeResponse.headers ?? {}),
      config,
      request: {},
    }
    if (fakeResponse.status >= 200 && fakeResponse.status < 300) {
      return response
    }
    throw new AxiosError('Request failed', AxiosError.ERR_BAD_RESPONSE, config, {}, response)
  }
  return { adapter, requests }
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

describe('httpClient', () => {
  it('sends JSON under /api with the session cookie and returns the data', async () => {
    const server = fakeServer({ status: 200, body: JSON.stringify({ id: '1', role: 'Admin' }) })

    const user = await httpClient.post<{ id: string; role: string }>(
      '/auth/login',
      { email: 'admin@askai.dev', password: 'secret' },
      { adapter: server.adapter },
    )

    expect(user).toEqual({ id: '1', role: 'Admin' })
    const request = server.requests[0]
    expect(request.baseURL).toBe('/api')
    expect(request.url).toBe('/auth/login')
    expect(request.withCredentials).toBe(true)
    expect(AxiosHeaders.from(request.headers).getContentType()).toContain('application/json')
    expect(request.data).toBe('{"email":"admin@askai.dev","password":"secret"}')
  })

  it('sends FormData as is', async () => {
    const server = fakeServer({ status: 200, body: '' })
    const formData = new FormData()
    formData.append('audio', new Blob(['wav']), 'phrase.wav')

    await httpClient.post('/audio/transcribe', formData, { adapter: server.adapter })

    expect(server.requests[0].data).toBe(formData)
  })

  it('resolves empty answers (204)', async () => {
    const server = fakeServer({ status: 204, body: '' })

    const result = await httpClient.delete('/documents/1', { adapter: server.adapter })

    expect(result).toBe('')
  })

  it('turns a ProblemDetails with code into an ApiError', async () => {
    const server = fakeServer({
      status: 401,
      body: JSON.stringify({
        status: 401,
        detail: 'Correo o contraseña incorrectos.',
        code: 'auth.invalid_credentials',
      }),
      headers: { 'Content-Type': 'application/problem+json' },
    })

    const apiError = await captureError(httpClient.post('/auth/login', {}, { adapter: server.adapter }))

    expect(apiError.status).toBe(401)
    expect(apiError.code).toBe('auth.invalid_credentials')
    expect(apiError.detail).toBe('Correo o contraseña incorrectos.')
  })

  it('uses the generic text when the error has no detail', async () => {
    const server = fakeServer({ status: 401, body: JSON.stringify({ title: 'Unauthorized', status: 401 }) })

    const apiError = await captureError(httpClient.get('/auth/me', { adapter: server.adapter }))

    expect(apiError.code).toBeUndefined()
    expect(apiError.detail).toBe(es.errors.generic)
  })

  it('reads Retry-After on 429', async () => {
    const server = fakeServer({
      status: 429,
      body: JSON.stringify({ detail: 'Hiciste demasiadas solicitudes seguidas.', code: 'request.rate_limited' }),
      headers: { 'Retry-After': '42' },
    })

    const apiError = await captureError(httpClient.post('/chat', {}, { adapter: server.adapter }))

    expect(apiError.code).toBe('request.rate_limited')
    expect(apiError.retryAfterSeconds).toBe(42)
  })

  it('reads the ProblemDetails of a stream request from its body stream', async () => {
    const errorBody = new Response(
      JSON.stringify({ detail: 'Selecciona al menos un archivo PDF.', code: 'document.no_files' }),
    ).body as ByteStream
    const server = fakeServer({ status: 400, body: errorBody })

    const apiError = await captureError(httpClient.stream('/documents', new FormData(), { adapter: server.adapter }))

    expect(apiError.status).toBe(400)
    expect(apiError.code).toBe('document.no_files')
  })

  it('reports an unreachable server with the network text', async () => {
    const adapter: AxiosAdapter = async (config) => {
      throw new AxiosError('Network Error', AxiosError.ERR_NETWORK, config)
    }

    const apiError = await captureError(httpClient.get('/documents', { adapter }))

    expect(apiError.status).toBe(0)
    expect(apiError.detail).toBe(es.errors.network)
  })
})
