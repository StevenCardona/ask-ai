import { es } from '@/i18n/es'

/** A failed API call. `detail` is always ready to show; branch on `code`, never on `detail`. */
export class ApiError extends Error {
  readonly status: number
  readonly code: string | undefined
  readonly detail: string
  readonly retryAfterSeconds: number | undefined

  constructor(status: number, detail: string, code?: string, retryAfterSeconds?: number) {
    super(detail)
    this.name = 'ApiError'
    this.status = status
    this.detail = detail
    this.code = code
    this.retryAfterSeconds = retryAfterSeconds
  }
}

interface ProblemDetails {
  detail?: string
  code?: string
}

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  /** Sent as JSON, or as is when it is `FormData`. */
  body?: unknown
  signal?: AbortSignal
}

/** Calls the API with the session cookie. Resolves with the JSON body (or `undefined` for empty responses). */
export async function request<TResponse>(path: string, options: RequestOptions = {}): Promise<TResponse> {
  const response = await requestStream(path, options)
  const text = await response.text()
  if (text.length === 0) {
    return undefined as TResponse
  }
  return JSON.parse(text) as TResponse
}

/**
 * Same as `request` but resolves with the successful `Response` itself, for Server-Sent Events streams
 * (read it with `readServerSentEvents`). Errors before the stream starts throw `ApiError`.
 */
export async function requestStream(path: string, options: RequestOptions = {}): Promise<Response> {
  const headers: Record<string, string> = {}
  let body: BodyInit | undefined

  if (options.body instanceof FormData) {
    body = options.body
  } else if (options.body !== undefined) {
    headers['Content-Type'] = 'application/json'
    body = JSON.stringify(options.body)
  }

  let response: Response
  try {
    response = await fetch(path, {
      method: options.method ?? 'GET',
      headers,
      body,
      credentials: 'include',
      signal: options.signal,
    })
  } catch (fetchError) {
    if (fetchError instanceof DOMException && fetchError.name === 'AbortError') {
      throw fetchError
    }
    throw new ApiError(0, es.errors.network)
  }

  if (!response.ok) {
    throw await toApiError(response)
  }

  return response
}

async function toApiError(response: Response): Promise<ApiError> {
  let problem: ProblemDetails = {}
  const contentType = response.headers.get('Content-Type') ?? ''
  if (contentType.includes('json')) {
    try {
      problem = (await response.json()) as ProblemDetails
    } catch {
      problem = {}
    }
  }

  const retryAfterHeader = response.headers.get('Retry-After')
  const retryAfterSeconds = retryAfterHeader === null ? undefined : Number.parseInt(retryAfterHeader, 10)

  return new ApiError(
    response.status,
    problem.detail ?? es.errors.generic,
    problem.code,
    Number.isNaN(retryAfterSeconds) ? undefined : retryAfterSeconds,
  )
}
